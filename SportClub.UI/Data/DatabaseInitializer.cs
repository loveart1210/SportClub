using Microsoft.EntityFrameworkCore;
using System.Diagnostics;

namespace SportClub.UI.Data
{
    public static class DatabaseInitializer
    {
        public static void Initialize()
        {
            using var context = new AppDbContext();
            try
            {
                context.Database.Migrate();
            }
            catch (Exception ex)
            {
                // Backend đã có cơ chế đồng bộ schema; không chặn UI startup bởi migration legacy.
                Debug.WriteLine($"[DatabaseInitializer] Skip legacy migration error: {ex.Message}");
            }
        }
    }
}

