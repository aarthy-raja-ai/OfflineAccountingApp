using System;
using System.Collections.Generic;
using System.Linq;

namespace OfflineAccounting.Application.Services
{
    /// <summary>
    /// Sales prediction and analytics service for forecasting and insights
    /// Note: This service provides calculation logic. Data access should be done through repositories.
    /// </summary>
    public class SalesPredictionService
    {

        /// <summary>
        /// Predict next month sales based on historical data
        /// </summary>
        public decimal PredictNextMonthSales(List<decimal> monthlySalesData)
        {
            if (monthlySalesData == null || !monthlySalesData.Any())
                return 0;

            // Simple moving average
            return monthlySalesData.Average();
        }

        /// <summary>
        /// Calculate days until stock runs out based on sales velocity
        /// </summary>
        public int CalculateDaysUntilStockOut(decimal currentStock, decimal dailySalesRate)
        {
            if (dailySalesRate <= 0)
                return int.MaxValue;

            return (int)Math.Ceiling(currentStock / dailySalesRate);
        }

        /// <summary>
        /// Determine alert severity based on days remaining
        /// </summary>
        public string GetStockAlertSeverity(int daysRemaining)
        {
            if (daysRemaining < 3)
                return "Critical";
            else if (daysRemaining < 7)
                return "Warning";
            else
                return "Normal";
        }

        /// <summary>
        /// Calculate sales trend direction and percentage change
        /// </summary>
        public SalesTrend CalculateSalesTrend(List<decimal> monthlySalesData)
        {
            if (monthlySalesData == null || monthlySalesData.Count < 2)
                return new SalesTrend { Direction = "Stable", ChangePercent = 0 };

            var firstMonth = monthlySalesData.First();
            var lastMonth = monthlySalesData.Last();

            if (firstMonth == 0)
                return new SalesTrend { Direction = "Stable", ChangePercent = 0 };

            var changePercent = ((lastMonth - firstMonth) / firstMonth) * 100;

            string direction;
            if (changePercent > 10)
                direction = "Increasing";
            else if (changePercent < -10)
                direction = "Decreasing";
            else
                direction = "Stable";

            return new SalesTrend
            {
                Direction = direction,
                ChangePercent = changePercent
            };
        }

        /// <summary>
        /// Calculate average order value
        /// </summary>
        public decimal CalculateAverageOrderValue(List<decimal> orderValues)
        {
            if (orderValues == null || !orderValues.Any())
                return 0;

            return orderValues.Average();
        }
    }

    public class LowStockAlert
    {
        public int ItemId { get; set; }
        public string ItemName { get; set; } = string.Empty;
        public decimal CurrentStock { get; set; }
        public int DaysRemaining { get; set; }
        public decimal DailySalesRate { get; set; }
        public string Severity { get; set; } = "Warning"; // Warning, Critical
    }

    public class BestSellingItem
    {
        public int ItemId { get; set; }
        public string ItemName { get; set; } = string.Empty;
        public decimal TotalQuantitySold { get; set; }
        public decimal TotalRevenue { get; set; }
        public int TransactionCount { get; set; }
    }

    public class SalesTrend
    {
        public string Direction { get; set; } = "Stable"; // Increasing, Stable, Decreasing
        public decimal ChangePercent { get; set; }
    }

    public class CustomerInsight
    {
        public int CustomerId { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public decimal TotalPurchases { get; set; }
        public int TransactionCount { get; set; }
        public decimal AverageOrderValue { get; set; }
        public DateTime LastPurchaseDate { get; set; }
    }
}
