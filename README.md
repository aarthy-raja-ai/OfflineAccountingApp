# 📊 Offline Accounting & GST

A comprehensive offline accounting and GST management application for small businesses in India. Built with WPF (.NET) for Windows desktop.

![.NET](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet)
![Platform](https://img.shields.io/badge/Platform-Windows-0078D6?logo=windows)
![License](https://img.shields.io/badge/License-MIT-green)
![PRs Welcome](https://img.shields.io/badge/PRs-welcome-brightgreen.svg)

## ✨ Features

### 📋 Core Functionality
- **Invoice Management** - Create GST-compliant invoices with auto-calculations
- **Purchase Bills** - Record purchases with OCR bill scanning
- **Quotations** - Generate professional quotations
- **Payment Tracking** - Track incoming/outgoing payments
- **Party Management** - Manage customers and vendors

### 💰 GST & Taxation
- Automatic CGST/SGST/IGST calculations
- GST Returns reports (GSTR-1, GSTR-3B summary)
- HSN code support
- Tax invoice templates

### 📦 Inventory
- Stock tracking with low-stock alerts
- Stock adjustments
- Item-wise reports
- Barcode support

### 📈 Reports & Analytics
- Sales reports (daily, monthly, yearly)
- Purchase reports
- Outstanding dues
- Profit & Loss summary
- Export to PDF/Excel

### 🆕 Latest Features
- 📷 **OCR Bill Scanning** - Scan purchase bills and auto-extract data
- 🖨️ **Enhanced Print Preview** - Professional print dialog with templates
- 🎨 **Themed Dialogs** - Consistent modern UI throughout
- 💳 **Payment Dialog** - Custom payment entry with modes

## 🚀 Getting Started

### Prerequisites
- Windows 10 or later
- .NET 10.0 SDK
- Visual Studio 2022 or VS Code

### Installation

```bash
# Clone the repository
git clone https://github.com/aarthy-raja-ai/OfflineAccountingApp.git

# Navigate to project
cd OfflineAccountingApp

# Restore dependencies
dotnet restore

# Build the project
dotnet build

# Run the application
dotnet run --project OfflineAccounting.WPF
```

## 📁 Project Structure

```
OfflineAccountingApp/
├── OfflineAccounting.Domain/          # Entities, Models, Interfaces
│   ├── Entities/                       # Database entities
│   ├── Models/                         # DTOs and view models
│   └── Constants/                      # App constants
├── OfflineAccounting.Application/      # Business logic & services
│   ├── Interfaces/                     # Repository & service interfaces
│   └── Services/                       # Application services
├── OfflineAccounting.Infrastructure/   # Data access & external services
│   ├── Data/                           # EF Core DbContext
│   ├── Repositories/                   # Repository implementations
│   └── Services/                       # Infrastructure services
└── OfflineAccounting.WPF/              # WPF Desktop Application
    ├── Views/                          # XAML views
    ├── ViewModels/                     # MVVM view models
    ├── Services/                       # WPF-specific services
    └── Dialogs/                        # Dialog windows
```

## 🛠️ Tech Stack

| Layer | Technology |
|-------|------------|
| UI Framework | WPF (Windows Presentation Foundation) |
| Language | C# 12 |
| Framework | .NET 10.0 |
| Database | SQLite (local) |
| ORM | Entity Framework Core |
| MVVM | CommunityToolkit.Mvvm |
| PDF Generation | Custom implementation |
| OCR | Windows.Media.Ocr |

## 🤝 Contributing

We welcome contributions! Here's how you can help:

### 🐛 Reporting Bugs
1. Check existing [Issues](https://github.com/aarthy-raja-ai/OfflineAccountingApp/issues)
2. Create a new issue with:
   - Clear title and description
   - Steps to reproduce
   - Expected vs actual behavior
   - Screenshots if applicable

### 🌟 Suggesting Features
Open an issue with the `enhancement` label describing:
- The feature you'd like
- Why it would be useful
- Any implementation ideas

### 💻 Code Contributions

1. **Fork** the repository
2. **Clone** your fork:
   ```bash
   git clone https://github.com/YOUR-USERNAME/OfflineAccountingApp.git
   ```
3. **Create** a feature branch:
   ```bash
   git checkout -b feature/amazing-feature
   ```
4. **Make** your changes and test thoroughly
5. **Commit** with clear messages:
   ```bash
   git commit -m "feat: add amazing feature"
   ```
6. **Push** to your fork:
   ```bash
   git push origin feature/amazing-feature
   ```
7. **Open** a Pull Request

### 📝 Coding Guidelines
- Follow C# naming conventions
- Use MVVM pattern for UI
- Add XML documentation for public APIs
- Write meaningful commit messages
- Keep PRs focused and small

### 🎯 Good First Issues
Look for issues labeled `good first issue` - these are great for newcomers!

## 📜 License

This project is licensed under the MIT License - see the [LICENSE](LICENSE) file for details.

## 👨‍💻 Author

**Aarthy Raja**
- GitHub: [@aarthy-raja-ai](https://github.com/aarthy-raja-ai)

## 🙏 Acknowledgments

- [CommunityToolkit.Mvvm](https://github.com/CommunityToolkit/dotnet) - MVVM framework
- [Entity Framework Core](https://github.com/dotnet/efcore) - ORM
- All contributors who help improve this project!

---

⭐ **Star this repo** if you find it useful!
