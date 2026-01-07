namespace OfflineAccounting.Application.Services;

public interface IImageService
{
    Task<string> SaveProductImageAsync(int itemId, string sourceImagePath);
    string? GetProductImagePath(int itemId);
    Task DeleteProductImageAsync(int itemId);
    string? GetThumbnailPath(int itemId);
}
