namespace OfflineAccounting.Application.Services;

public interface IPricePredictionService
{
    Task<PriceSuggestion> PredictPriceAsync(int itemId);
    Task<PriceSuggestion> PredictPriceForNewItemAsync(string category, decimal purchasePrice);
}

public record PriceSuggestion(
    decimal SuggestedPrice,
    decimal MinPrice,
    decimal MaxPrice,
    decimal Confidence,
    string Reasoning
);
