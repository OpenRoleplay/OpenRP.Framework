using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OpenRP.Framework.Database.Models;
using OpenRP.Framework.Features.Accounts.Helpers;

namespace OpenRP.Framework.Features.Accounts.Models.Configuration
{
    public class AccountModelConfiguration : IEntityTypeConfiguration<AccountModel>
    {
        // Case-insensitive, and exists in both MySQL and MariaDB (unlike MySQL 8's utf8mb4_0900_ai_ci).
        private const string CaseInsensitiveCollation = "utf8mb4_general_ci";

        public void Configure(EntityTypeBuilder<AccountModel> builder)
        {
            builder.ToTable("Accounts");

            builder.Property(a => a.Username)
                .IsRequired()
                .HasMaxLength(UsernameRules.MaxLength)
                .UseCollation(CaseInsensitiveCollation);

            // The database refuses a second account with the same name, in any letter case. Several servers and
            // the website create accounts, so a check in code alone can't stop two of them racing.
            builder.HasIndex(a => a.Username)
                .IsUnique();
        }
    }
}
