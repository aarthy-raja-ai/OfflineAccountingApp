using System;
using System.Collections.Generic;
using System.Linq;

namespace OfflineAccounting.Application.Services
{
    /// <summary>
    /// AI-powered fuzzy search service with typo correction and smart matching
    /// </summary>
    public class FuzzySearchService
    {
        /// <summary>
        /// Performs fuzzy search on a collection of items
        /// </summary>
        /// <typeparam name="T">Type of items to search</typeparam>
        /// <param name="items">Collection of items</param>
        /// <param name="searchText">Search query</param>
        /// <param name="propertySelector">Function to extract searchable text from item</param>
        /// <param name="threshold">Minimum similarity score (0-1), default 0.6</param>
        /// <returns>Filtered and sorted list of items</returns>
        public List<T> Search<T>(IEnumerable<T> items, string searchText, Func<T, string> propertySelector, double threshold = 0.6)
        {
            if (string.IsNullOrWhiteSpace(searchText))
                return items.ToList();

            var searchLower = searchText.ToLower().Trim();
            
            var results = items
                .Select(item => new
                {
                    Item = item,
                    Text = propertySelector(item) ?? string.Empty,
                    Score = CalculateSimilarity(propertySelector(item) ?? string.Empty, searchLower)
                })
                .Where(x => x.Score >= threshold)
                .OrderByDescending(x => x.Score)
                .Select(x => x.Item)
                .ToList();

            return results;
        }

        /// <summary>
        /// Calculates similarity score between two strings using Levenshtein distance
        /// </summary>
        private double CalculateSimilarity(string source, string target)
        {
            if (string.IsNullOrEmpty(source) || string.IsNullOrEmpty(target))
                return 0;

            source = source.ToLower();
            target = target.ToLower();

            // Exact match
            if (source == target)
                return 1.0;

            // Contains match (high score)
            if (source.Contains(target))
                return 0.9;

            // Starts with match
            if (source.StartsWith(target))
                return 0.85;

            // Fuzzy match using Levenshtein distance
            int distance = LevenshteinDistance(source, target);
            int maxLength = Math.Max(source.Length, target.Length);
            
            double similarity = 1.0 - ((double)distance / maxLength);
            
            return similarity;
        }

        /// <summary>
        /// Calculates Levenshtein distance (edit distance) between two strings
        /// </summary>
        private int LevenshteinDistance(string source, string target)
        {
            if (string.IsNullOrEmpty(source))
                return target?.Length ?? 0;

            if (string.IsNullOrEmpty(target))
                return source.Length;

            int sourceLength = source.Length;
            int targetLength = target.Length;

            var matrix = new int[sourceLength + 1, targetLength + 1];

            // Initialize first column and row
            for (int i = 0; i <= sourceLength; i++)
                matrix[i, 0] = i;

            for (int j = 0; j <= targetLength; j++)
                matrix[0, j] = j;

            // Calculate distances
            for (int i = 1; i <= sourceLength; i++)
            {
                for (int j = 1; j <= targetLength; j++)
                {
                    int cost = (target[j - 1] == source[i - 1]) ? 0 : 1;

                    matrix[i, j] = Math.Min(
                        Math.Min(
                            matrix[i - 1, j] + 1,      // deletion
                            matrix[i, j - 1] + 1),     // insertion
                        matrix[i - 1, j - 1] + cost);  // substitution
                }
            }

            return matrix[sourceLength, targetLength];
        }

        /// <summary>
        /// Suggests corrections for typos based on available items
        /// </summary>
        public string SuggestCorrection<T>(IEnumerable<T> items, string searchText, Func<T, string> propertySelector)
        {
            if (string.IsNullOrWhiteSpace(searchText))
                return searchText;

            var bestMatch = items
                .Select(item => new
                {
                    Text = propertySelector(item) ?? string.Empty,
                    Score = CalculateSimilarity(propertySelector(item) ?? string.Empty, searchText)
                })
                .OrderByDescending(x => x.Score)
                .FirstOrDefault();

            // Only suggest if similarity is high enough (0.7-0.95)
            if (bestMatch != null && bestMatch.Score >= 0.7 && bestMatch.Score < 1.0)
                return bestMatch.Text;

            return searchText;
        }

        /// <summary>
        /// Highlights matching portions of text
        /// </summary>
        public string HighlightMatch(string text, string searchText)
        {
            if (string.IsNullOrWhiteSpace(searchText) || string.IsNullOrWhiteSpace(text))
                return text;

            // Simple highlighting - can be enhanced with HTML/XAML formatting
            int index = text.IndexOf(searchText, StringComparison.OrdinalIgnoreCase);
            if (index >= 0)
            {
                return text.Substring(0, index) + 
                       "**" + text.Substring(index, searchText.Length) + "**" + 
                       text.Substring(index + searchText.Length);
            }

            return text;
        }
    }
}
