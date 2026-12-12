using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OpenRP.Framework.Database.Models;

namespace OpenRP.Framework.Features.Properties.Models.Configurations
{
    public class PropertyModelConfiguration : IEntityTypeConfiguration<PropertyModel>
    {
        public void Configure(EntityTypeBuilder<PropertyModel> builder)
        {
            // Deleting a jurisdiction leaves its properties without one, instead of deleting them.
            builder.HasOne(property => property.Jurisdiction)
                   .WithMany()
                   .HasForeignKey(property => property.JurisdictionId)
                   .OnDelete(DeleteBehavior.SetNull);

            // Deleting the owning character or faction leaves the property without an owner.
            builder.HasOne(property => property.OwnerCharacter)
                   .WithMany()
                   .HasForeignKey(property => property.OwnerCharacterId)
                   .OnDelete(DeleteBehavior.SetNull);

            builder.HasOne(property => property.OwnerFaction)
                   .WithMany()
                   .HasForeignKey(property => property.OwnerFactionId)
                   .OnDelete(DeleteBehavior.SetNull);
        }
    }
}
