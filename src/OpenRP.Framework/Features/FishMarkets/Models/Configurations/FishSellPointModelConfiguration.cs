using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OpenRP.Framework.Database.Models;

namespace OpenRP.Framework.Features.FishMarkets.Models.Configurations
{
    public class FishSellPointModelConfiguration : IEntityTypeConfiguration<FishSellPointModel>
    {
        public void Configure(EntityTypeBuilder<FishSellPointModel> builder)
        {
            builder.ToTable("FishSellPoints");

            builder.HasOne(point => point.FishMarket)
                   .WithMany(market => market.SellPoints)
                   .HasForeignKey(point => point.FishMarketId)
                   .OnDelete(DeleteBehavior.Cascade);

            // Deleting the property the point stands in puts the point outside, like a door.
            builder.HasOne(point => point.InsideProperty)
                   .WithMany()
                   .HasForeignKey(point => point.InsidePropertyId)
                   .OnDelete(DeleteBehavior.SetNull);
        }
    }
}
