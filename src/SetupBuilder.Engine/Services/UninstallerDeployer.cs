using SetupBuilder.Core.Manifest;
using SetupBuilder.Core.Payload;

namespace SetupBuilder.Engine.Services;

/// <summary>Kurulum dizinine çalışır durumda bir Uninstall.exe bırakır.</summary>
/// <remarks>
/// AYRI BİR KALDIRICI DERLEMESİNE GEREK YOK.
///
/// Çalışan Setup.exe şu yapıdadır:
///     [ Engine PE ][ payload ][ footer ]
///                  ^ PayloadOffset
///
/// İlk <c>PayloadOffset</c> baytı, payload eklenmeden önceki Engine'in TAM
/// kopyasıdır. Bu diliмi kurulum dizinine "Uninstall.exe" olarak yazdığımızda
/// tek başına çalışabilen bir exe elde ederiz. Bu exe kendi sonunda payload
/// bulamaz; zaten "--uninstall" anahtarıyla çağrıldığı için payload aramaz,
/// doğrudan install.log.json'ı okur.
/// </remarks>
public static class UninstallerDeployer
{
    /// <summary>Uninstall.exe'yi kurulum dizinine yazar ve tam yolunu döner.</summary>
    public static string Deploy(PayloadFooter footer, string installPath)
    {
        var selfPath = Environment.ProcessPath
            ?? throw new InvalidOperationException("Çalışan sürecin yolu belirlenemedi.");

        var targetPath = Path.Combine(installPath, ManifestConstants.UninstallerFileName);

        using var source = new FileStream(selfPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var target = new FileStream(targetPath, FileMode.Create, FileAccess.ReadWrite, FileShare.None);

        // Yalnızca payload'dan ÖNCEKİ kısmı kopyala.
        CopyExactly(source, target, footer.PayloadOffset);

        // Setup.exe imzalıysa PE başlığı, kopyada artık bulunmayan sertifika
        // tablosunu gösterir; Windows böyle bir dosyayı bozuk sayabilir. Girdiyi
        // temizleyip Uninstall.exe'yi düzgün, imzasız bir exe olarak bırak.
        PeSecurityDirectory.Clear(target);

        return targetPath;
    }

    private static void CopyExactly(Stream source, Stream destination, long count)
    {
        var buffer = new byte[81920];
        long remaining = count;

        while (remaining > 0)
        {
            var toRead = (int)Math.Min(buffer.Length, remaining);
            var read = source.Read(buffer, 0, toRead);
            if (read <= 0) throw new EndOfStreamException("Engine şablonu beklenenden kısa.");

            destination.Write(buffer, 0, read);
            remaining -= read;
        }
    }
}
