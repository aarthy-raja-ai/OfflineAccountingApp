using System.Collections.Generic;

namespace OfflineAccounting.Domain.Constants
{
    public static class Constants
    {
        public static readonly List<string> IndianStates = new List<string>
        {
            "Andhra Pradesh", "Arunachal Pradesh", "Assam", "Bihar", "Chhattisgarh", 
            "Goa", "Gujarat", "Haryana", "Himachal Pradesh", "Jharkhand", 
            "Karnataka", "Kerala", "Madhya Pradesh", "Maharashtra", "Manipur", 
            "Meghalaya", "Mizoram", "Nagaland", "Odisha", "Punjab", 
            "Rajasthan", "Sikkim", "Tamil Nadu", "Telangana", "Tripura", 
            "Uttar Pradesh", "Uttarakhand", "West Bengal", 
            "Andaman and Nicobar Islands", "Chandigarh", 
            "Dadra and Nagar Haveli and Daman and Diu", 
            "Delhi", "Jammu and Kashmir", "Ladakh", "Lakshadweep", "Puducherry"
        };

        public static readonly List<string> GstTypes = new List<string>
        {
            "Unregistered",
            "Registered-Regular",
            "Registered-Composition",
            "Consumer"
        };
    }
}
