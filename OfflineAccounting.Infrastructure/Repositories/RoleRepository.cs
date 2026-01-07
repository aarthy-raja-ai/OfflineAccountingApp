using Microsoft.EntityFrameworkCore;
using OfflineAccounting.Application.Interfaces.Repositories;
using OfflineAccounting.Domain.Entities;
using OfflineAccounting.Infrastructure.Data;
using OfflineAccounting.Infrastructure.Logging;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace OfflineAccounting.Infrastructure.Repositories
{
    public class RoleRepository : GenericRepository<Role>, IRoleRepository
    {
        public RoleRepository(AppDbContext context, ILoggingService logger) : base(context, logger)
        {
        }

        public async Task<Role?> GetByNameAsync(string name)
        {
            return await _context.Roles
                .Include(r => r.Permissions)
                .FirstOrDefaultAsync(r => r.Name == name);
        }

        public async Task<Role?> GetWithPermissionsAsync(int roleId)
        {
            return await _context.Roles
                .Include(r => r.Permissions)
                .FirstOrDefaultAsync(r => r.Id == roleId);
        }

        public async Task<IEnumerable<Role>> GetAllWithPermissionsAsync()
        {
            return await _context.Roles
                .Include(r => r.Permissions)
                .ToListAsync();
        }

        public async Task SeedDefaultRolesAsync()
        {
            var modules = new[] { "Dashboard", "Invoice", "Payment", "Party", "Item", "Expense", "Purchase", "Report", "Settings" };

            // Check if Admin role exists
            var adminRole = await GetByNameAsync("Admin");
            if (adminRole == null)
            {
                adminRole = new Role
                {
                    Name = "Admin",
                    Description = "Full access to all modules",
                    IsSystemRole = true
                };
                await _context.Roles.AddAsync(adminRole);
                await _context.SaveChangesAsync();

                // Admin gets all permissions
                foreach (var module in modules)
                {
                    var permission = new Permission
                    {
                        RoleId = adminRole.Id,
                        Module = module,
                        CanView = true,
                        CanCreate = true,
                        CanEdit = true,
                        CanDelete = true,
                        CanExport = true
                    };
                    await _context.Permissions.AddAsync(permission);
                }
                await _context.SaveChangesAsync();
            }

            // Check if Accountant role exists
            var accountantRole = await GetByNameAsync("Accountant");
            if (accountantRole == null)
            {
                accountantRole = new Role
                {
                    Name = "Accountant",
                    Description = "Access to accounting features without admin settings",
                    IsSystemRole = true
                };
                await _context.Roles.AddAsync(accountantRole);
                await _context.SaveChangesAsync();

                // Accountant permissions
                foreach (var module in modules)
                {
                    var permission = new Permission
                    {
                        RoleId = accountantRole.Id,
                        Module = module,
                        CanView = true,
                        CanCreate = module != "Settings",
                        CanEdit = module != "Settings",
                        CanDelete = false,
                        CanExport = true
                    };
                    await _context.Permissions.AddAsync(permission);
                }
                await _context.SaveChangesAsync();
            }

            // Check if Staff role exists
            var staffRole = await GetByNameAsync("Staff");
            if (staffRole == null)
            {
                staffRole = new Role
                {
                    Name = "Staff",
                    Description = "Limited access for data entry",
                    IsSystemRole = true
                };
                await _context.Roles.AddAsync(staffRole);
                await _context.SaveChangesAsync();

                // Staff permissions - view only for most, create for invoice/payment
                foreach (var module in modules)
                {
                    var permission = new Permission
                    {
                        RoleId = staffRole.Id,
                        Module = module,
                        CanView = module != "Settings" && module != "Report",
                        CanCreate = module == "Invoice" || module == "Payment",
                        CanEdit = false,
                        CanDelete = false,
                        CanExport = false
                    };
                    await _context.Permissions.AddAsync(permission);
                }
                await _context.SaveChangesAsync();
            }
        }
    }
}
