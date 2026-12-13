using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OpenRP.Framework.Database.Models;

namespace OpenRP.Framework.Features.FishMarkets.Models.Configurations
{
    public class FishMarketModelConfiguration : IEntityTypeConfiguration<FishMarketModel>
    {
        public void Configure(EntityTypeBuilder<FishMarketModel> builder)
        {
            builder.ToTable("FishMarkets");

            // A property has one fish market at most.
            builder.HasIndex(market => market.PropertyId)
                   .IsUnique();

            builder.Property(market => market.PricePerGram).HasColumnType("decimal(18,6)");

            builder.HasOne(market => market.Property)
                   .WithMany()
                   .HasForeignKey(market => market.PropertyId)
                   .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(market => market.StorageInventory)
                   .WithMany()
                   .HasForeignKey(market => market.StorageInventoryId)
                   .OnDelete(DeleteBehavior.Cascade);

            // A closed or deleted account just stops paying until the owner picks another.
            builder.HasOne(market => market.PayingAccount)
                   .WithMany()
                   .HasForeignKey(market => market.PayingAccountId)
                   .OnDelete(DeleteBehavior.SetNull);
        }
    }
}
