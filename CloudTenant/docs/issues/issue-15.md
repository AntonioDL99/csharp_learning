# Issue #15: Large Payload Handling - No Size Limit

## Categoria
`Edge Cases` - P2 (Functionality)

## Difficoltà
⭐⭐⭐

## Tempo Stimato
25-35 minuti

## Descrizione del Problema
Un utente malintenzionato ha caricato un file da 10GB, causando il crash del server per esaurimento memoria. Il sistema non ha limiti sulla dimensione dei file caricati.

## Passaggi per Riprodurre
1. Tentare di caricare un file molto grande (es. 1GB+)
2. Il server tenta di caricare tutto in memoria
3. OutOfMemoryException o crash del processo

## Comportamento Atteso
Il sistema dovrebbe rifiutare file oltre un limite configurabile e usare streaming per file grandi.

## Comportamento Attuale
`FileStorageService` non ha validazione delle dimensioni e carica tutto in memoria.

## File Coinvolti
- `src/CloudTenant.Infrastructure/Services/FileStorageService.cs`
- `src/CloudTenant.Application/Services/FileService.cs`

## Hints (Spoiler - Non leggere subito!)
<details>
<summary>Hint 1</summary>
Cerca `MaxFileSizeBytes` nel `FileStorageService`. A cosa è impostato?
</details>

<details>
<summary>Hint 2</summary>
`MaxFileSizeBytes = long.MaxValue` - non c'è limite! Aggiungi validazione e usa streaming invece di `CopyToAsync` su tutto il file.
</details>

<details>
<summary>Soluzione</summary>

```csharp
// FileStorageService.cs
private const long MaxFileSizeBytes = 100 * 1024 * 1024; // 100MB limit

public async Task<string> UploadAsync(Guid tenantId, string fileName, Stream content, CancellationToken cancellationToken = default)
{
    // Verifica dimensione
    if (content.CanSeek && content.Length > MaxFileSizeBytes)
    {
        throw new ArgumentException($"File size exceeds maximum allowed ({MaxFileSizeBytes / 1024 / 1024}MB)");
    }

    var tenantPath = Path.Combine(_basePath, tenantId.ToString());
    Directory.CreateDirectory(tenantPath);

    var uniqueFileName = $"{Guid.NewGuid()}_{SanitizeFileName(fileName)}";
    var fullPath = Path.Combine(tenantPath, uniqueFileName);

    // Usa streaming con buffer limitato
    const int bufferSize = 81920; // 80KB buffer
    long totalBytesRead = 0;

    await using var fileStream = new FileStream(fullPath, FileMode.Create, FileAccess.Write, FileShare.None, bufferSize, useAsync: true);

    var buffer = new byte[bufferSize];
    int bytesRead;
    while ((bytesRead = await content.ReadAsync(buffer, cancellationToken)) > 0)
    {
        totalBytesRead += bytesRead;
        if (totalBytesRead > MaxFileSizeBytes)
        {
            // Cleanup e throw
            fileStream.Close();
            File.Delete(fullPath);
            throw new ArgumentException($"File size exceeds maximum allowed");
        }
        await fileStream.WriteAsync(buffer.AsMemory(0, bytesRead), cancellationToken);
    }

    return fullPath;
}
```

</details>

## Concetti di Apprendimento
- Stream processing vs buffering
- Memory-efficient file handling
- Input validation
- Denial of Service prevention

## Risorse Utili
- [File uploads in ASP.NET Core](https://docs.microsoft.com/en-us/aspnet/core/mvc/models/file-uploads)
- [Streaming large files](https://docs.microsoft.com/en-us/aspnet/core/mvc/models/file-uploads#upload-large-files-with-streaming)
