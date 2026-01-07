using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.IO;
using OfflineAccounting.Domain.Entities;

namespace OfflineAccounting.Application.Services
{
    /// <summary>
    /// User preference service for learning and storing user behavior patterns
    /// </summary>
    public class UserPreferenceService
    {
        private readonly string _preferencesPath;
        private UserPreferences _preferences;

        public UserPreferenceService()
        {
            var appDataPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "OfflineAccounting"
            );
            Directory.CreateDirectory(appDataPath);
            _preferencesPath = Path.Combine(appDataPath, "user_preferences.json");
            
            LoadPreferences();
        }

        private void LoadPreferences()
        {
            try
            {
                if (File.Exists(_preferencesPath))
                {
                    var json = File.ReadAllText(_preferencesPath);
                    _preferences = JsonSerializer.Deserialize<UserPreferences>(json) ?? new UserPreferences();
                }
                else
                {
                    _preferences = new UserPreferences();
                }
            }
            catch
            {
                _preferences = new UserPreferences();
            }
        }

        private void SavePreferences()
        {
            try
            {
                var json = JsonSerializer.Serialize(_preferences, new JsonSerializerOptions 
                { 
                    WriteIndented = true 
                });
                File.WriteAllText(_preferencesPath, json);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to save preferences: {ex.Message}");
            }
        }

        /// <summary>
        /// Track frequently used customer
        /// </summary>
        public void TrackCustomerUsage(int customerId, string customerName)
        {
            if (!_preferences.FrequentCustomers.ContainsKey(customerId))
            {
                _preferences.FrequentCustomers[customerId] = new FrequentItem
                {
                    Id = customerId,
                    Name = customerName,
                    UsageCount = 0,
                    LastUsed = DateTime.Now
                };
            }

            _preferences.FrequentCustomers[customerId].UsageCount++;
            _preferences.FrequentCustomers[customerId].LastUsed = DateTime.Now;
            SavePreferences();
        }

        /// <summary>
        /// Track frequently used item
        /// </summary>
        public void TrackItemUsage(int itemId, string itemName)
        {
            if (!_preferences.FrequentItems.ContainsKey(itemId))
            {
                _preferences.FrequentItems[itemId] = new FrequentItem
                {
                    Id = itemId,
                    Name = itemName,
                    UsageCount = 0,
                    LastUsed = DateTime.Now
                };
            }

            _preferences.FrequentItems[itemId].UsageCount++;
            _preferences.FrequentItems[itemId].LastUsed = DateTime.Now;
            SavePreferences();
        }

        /// <summary>
        /// Track customer-item associations
        /// </summary>
        public void TrackCustomerItemPair(int customerId, int itemId)
        {
            if (!_preferences.CustomerItemPairs.ContainsKey(customerId))
            {
                _preferences.CustomerItemPairs[customerId] = new List<int>();
            }

            if (!_preferences.CustomerItemPairs[customerId].Contains(itemId))
            {
                _preferences.CustomerItemPairs[customerId].Add(itemId);
                SavePreferences();
            }
        }

        /// <summary>
        /// Get most frequently used customers
        /// </summary>
        public List<FrequentItem> GetFrequentCustomers(int topN = 10)
        {
            return _preferences.FrequentCustomers.Values
                .OrderByDescending(x => x.UsageCount)
                .ThenByDescending(x => x.LastUsed)
                .Take(topN)
                .ToList();
        }

        /// <summary>
        /// Get most frequently used items
        /// </summary>
        public List<FrequentItem> GetFrequentItems(int topN = 10)
        {
            return _preferences.FrequentItems.Values
                .OrderByDescending(x => x.UsageCount)
                .ThenByDescending(x => x.LastUsed)
                .Take(topN)
                .ToList();
        }

        /// <summary>
        /// Get suggested items for a customer based on history
        /// </summary>
        public List<int> GetSuggestedItemsForCustomer(int customerId)
        {
            if (_preferences.CustomerItemPairs.ContainsKey(customerId))
            {
                return _preferences.CustomerItemPairs[customerId];
            }
            return new List<int>();
        }

        /// <summary>
        /// Set default payment mode
        /// </summary>
        public void SetDefaultPaymentMode(string paymentMode)
        {
            _preferences.DefaultPaymentMode = paymentMode;
            SavePreferences();
        }

        /// <summary>
        /// Get default payment mode
        /// </summary>
        public string GetDefaultPaymentMode()
        {
            return _preferences.DefaultPaymentMode ?? "Cash";
        }

        /// <summary>
        /// Set default tax rate
        /// </summary>
        public void SetDefaultTaxRate(decimal taxRate)
        {
            _preferences.DefaultTaxRate = taxRate;
            SavePreferences();
        }

        /// <summary>
        /// Get default tax rate
        /// </summary>
        public decimal GetDefaultTaxRate()
        {
            return _preferences.DefaultTaxRate;
        }
    }

    public class UserPreferences
    {
        public Dictionary<int, FrequentItem> FrequentCustomers { get; set; } = new();
        public Dictionary<int, FrequentItem> FrequentItems { get; set; } = new();
        public Dictionary<int, List<int>> CustomerItemPairs { get; set; } = new();
        public string? DefaultPaymentMode { get; set; }
        public decimal DefaultTaxRate { get; set; } = 18;
    }

    public class FrequentItem
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public int UsageCount { get; set; }
        public DateTime LastUsed { get; set; }
    }
}
