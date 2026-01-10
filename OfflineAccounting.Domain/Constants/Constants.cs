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

        // Payment modes
        public static class PaymentModes
        {
            public const string Cash = "Cash";
            public const string Bank = "Bank";
            public const string Credit = "Credit";
            public const string UPI = "UPI";
            public const string Cheque = "Cheque";
            
            public static readonly List<string> All = new List<string> { Cash, Bank, Credit, UPI, Cheque };
        }

        // Payment types
        public static class PaymentTypes
        {
            public const string Receipt = "Receipt";   // Money In
            public const string Payment = "Payment";   // Money Out
            
            public static readonly List<string> All = new List<string> { Receipt, Payment };
        }

        // Party types
        public static class PartyTypes
        {
            public const string Customer = "Customer";
            public const string Vendor = "Vendor";
            
            public static readonly List<string> All = new List<string> { Customer, Vendor };
        }

        // Default values
        public const string DefaultState = "Tamil Nadu";
        public const string DefaultStateCode = "TN";
    }
}
