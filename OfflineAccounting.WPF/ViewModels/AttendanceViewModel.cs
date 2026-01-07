using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using OfflineAccounting.Application.Interfaces.Services;
using OfflineAccounting.Domain.Entities;
using OfflineAccounting.Infrastructure.Data;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;

namespace OfflineAccounting.WPF.ViewModels
{
    public partial class AttendanceViewModel : ObservableObject
    {
        private readonly AppDbContext _context;
        private readonly IUserContext _userContext;

        [ObservableProperty]
        private ObservableCollection<Staff> _staffList = new();

        [ObservableProperty]
        private ObservableCollection<Attendance> _attendanceRecords = new();

        [ObservableProperty]
        private Staff? _selectedStaff;

        [ObservableProperty]
        private DateTime _selectedDate = DateTime.Today;

        [ObservableProperty]
        private string _checkInTime = "09:00";

        [ObservableProperty]
        private string _checkOutTime = "18:00";

        [ObservableProperty]
        private string _notes = string.Empty;

        public ObservableCollection<string> StatusOptions { get; } = new()
        {
            "Present", "Absent", "Half-Day", "Leave", "Holiday", "Late"
        };

        [ObservableProperty]
        private string _selectedStatus = "Present";

        public AttendanceViewModel(AppDbContext context, IUserContext userContext)
        {
            _context = context;
            _userContext = userContext;
            _ = InitializeAsync();
        }

        private async Task InitializeAsync()
        {
            await LoadStaffAsync();
            await LoadAttendanceAsync();
        }

        [RelayCommand]
        public async Task LoadStaffAsync()
        {
            if (_userContext.ActiveCompany == null) return;

            var staff = await _context.Staff
                .IgnoreQueryFilters()
                .Where(s => s.CompanyId == _userContext.ActiveCompany.Id && s.IsActive)
                .OrderBy(s => s.Name)
                .ToListAsync();

            StaffList = new ObservableCollection<Staff>(staff);
        }

        [RelayCommand]
        public async Task LoadAttendanceAsync()
        {
            if (_userContext.ActiveCompany == null) return;

            var records = await _context.Attendances
                .IgnoreQueryFilters()
                .Include(a => a.Staff)
                .Where(a => a.CompanyId == _userContext.ActiveCompany.Id && a.Date.Date == SelectedDate.Date)
                .OrderBy(a => a.Staff.Name)
                .ToListAsync();

            AttendanceRecords = new ObservableCollection<Attendance>(records);
        }

        [RelayCommand]
        public async Task MarkAttendanceAsync()
        {
            if (SelectedStaff == null)
            {
                MessageBox.Show("Please select a staff member.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                // Check if already marked
                var existing = await _context.Attendances
                    .IgnoreQueryFilters()
                    .FirstOrDefaultAsync(a => 
                        a.StaffId == SelectedStaff.Id && 
                        a.Date.Date == SelectedDate.Date);

                TimeSpan? checkIn = null;
                TimeSpan? checkOut = null;

                if (TimeSpan.TryParse(CheckInTime, out var ci)) checkIn = ci;
                if (TimeSpan.TryParse(CheckOutTime, out var co)) checkOut = co;

                if (existing != null)
                {
                    existing.CheckIn = checkIn;
                    existing.CheckOut = checkOut;
                    existing.Status = SelectedStatus;
                    existing.Notes = Notes;
                    _context.Attendances.Update(existing);
                }
                else
                {
                    var attendance = new Attendance
                    {
                        StaffId = SelectedStaff.Id,
                        Date = SelectedDate,
                        CheckIn = checkIn,
                        CheckOut = checkOut,
                        Status = SelectedStatus,
                        Notes = Notes,
                        CompanyId = _userContext.ActiveCompany!.Id
                    };
                    _context.Attendances.Add(attendance);
                }

                await _context.SaveChangesAsync();
                MessageBox.Show("Attendance marked successfully!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);

                // Reset
                SelectedStaff = null;
                Notes = string.Empty;
                SelectedStatus = "Present";
                await LoadAttendanceAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error marking attendance: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        [RelayCommand]
        public async Task MarkAllPresentAsync()
        {
            if (_userContext.ActiveCompany == null) return;

            var result = MessageBox.Show("Mark all staff as Present for today?", "Confirm", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (result != MessageBoxResult.Yes) return;

            try
            {
                foreach (var staff in StaffList)
                {
                    var existing = await _context.Attendances
                        .IgnoreQueryFilters()
                        .FirstOrDefaultAsync(a => a.StaffId == staff.Id && a.Date.Date == SelectedDate.Date);

                    if (existing == null)
                    {
                        var attendance = new Attendance
                        {
                            StaffId = staff.Id,
                            Date = SelectedDate,
                            CheckIn = TimeSpan.Parse("09:00"),
                            CheckOut = TimeSpan.Parse("18:00"),
                            Status = "Present",
                            CompanyId = _userContext.ActiveCompany.Id
                        };
                        _context.Attendances.Add(attendance);
                    }
                }

                await _context.SaveChangesAsync();
                await LoadAttendanceAsync();
                MessageBox.Show("All staff marked present!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        partial void OnSelectedDateChanged(DateTime value)
        {
            _ = LoadAttendanceAsync();
        }
    }
}
