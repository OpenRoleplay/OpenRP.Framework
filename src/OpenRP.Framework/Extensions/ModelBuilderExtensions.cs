using Microsoft.EntityFrameworkCore;
using OpenRP.Framework.Database.Models;
using OpenRP.Framework.Features.AccountSettingsFeature.Models.Configuration;
using OpenRP.Framework.Features.Actors.Models.Configurations;
using OpenRP.Framework.Features.Accounts.Models.Configuration;
using OpenRP.Framework.Features.Characters.Models.Configuration;
using OpenRP.Framework.Features.Currencies.Models.Configuration;
using OpenRP.Framework.Features.Currencies.Models.DefaultData;
using OpenRP.Framework.Features.DroppedItems.Models.Configurations;
using OpenRP.Framework.Features.Factions.Models.Configurations;
using OpenRP.Framework.Features.Fishing.Models;
using OpenRP.Framework.Features.FishMarkets.Models.Configurations;
using OpenRP.Framework.Features.Fishing.Models.DefaultData;
using OpenRP.Framework.Features.Inventories.Models.Configurations;
using OpenRP.Framework.Features.Inventories.Models.DefaultData;
using OpenRP.Framework.Features.Items.Models.Configurations;
using OpenRP.Framework.Features.Items.Models.DefaultData;
using OpenRP.Framework.Features.Jurisdictions.Models.Configurations;
using OpenRP.Framework.Features.Maps.Models.Configurations;
using OpenRP.Framework.Features.Permissions.Models.Configurations;
using OpenRP.Framework.Features.Permissions.Models.DefaultData;
using OpenRP.Framework.Features.Phones.Models.Configurations;
using OpenRP.Framework.Features.Radios.Models.Configurations;
using OpenRP.Framework.Features.Banking.Models.Configurations;
using OpenRP.Framework.Features.Properties.Models.Configurations;
using OpenRP.Framework.Features.Vehicles.Models.Configurations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OpenRP.Framework.Extensions
{
    public static partial class ModelBuilderExtensions
    {
        public static ModelBuilder ApplyOpenRoleplayFrameworkModelConfigurations(this ModelBuilder modelBuilder)
        {
            modelBuilder.ApplyConfiguration(new AccountModelConfiguration());
            modelBuilder.ApplyConfiguration(new AccountSettingsModelConfiguration());

            modelBuilder.ApplyConfiguration(new CharacterModelConfiguration());

            modelBuilder.ApplyConfiguration(new CurrencyModelConfiguration());
            modelBuilder.ApplyConfiguration(new CurrencyModelDefaultData());
            modelBuilder.ApplyConfiguration(new CurrencyUnitModelConfiguration());
            modelBuilder.ApplyConfiguration(new CurrencyUnitModelDefaultData());

            modelBuilder.ApplyConfiguration(new DroppedInventoryItemModelConfiguration());

            modelBuilder.ApplyConfiguration(new FactionRankModelConfiguration());
            modelBuilder.ApplyConfiguration(new FactionMemberModelConfiguration());
            modelBuilder.ApplyConfiguration(new FactionRankPermissionModelConfiguration());
            modelBuilder.ApplyConfiguration(new FactionPermissionModelConfiguration());

            modelBuilder.ApplyConfiguration(new ActorModelConfiguration());
            modelBuilder.ApplyConfiguration(new ActorPermissionModelConfiguration());

            modelBuilder.ApplyConfiguration(new FishLootModelConfiguration());
            modelBuilder.ApplyConfiguration(new FishLootModelDefaultData());
            modelBuilder.ApplyConfiguration(new VehicleFishingNetModelConfiguration());
            modelBuilder.ApplyConfiguration(new FishMarketModelConfiguration());
            modelBuilder.ApplyConfiguration(new FishSellPointModelConfiguration());

            modelBuilder.ApplyConfiguration(new InventoryItemModelConfiguration());

            modelBuilder.ApplyConfiguration(new InventoryModelDefaultData());

            modelBuilder.ApplyConfiguration(new ItemModelConfiguration());
            modelBuilder.ApplyConfiguration(new ItemModelDefaultData());

            modelBuilder.ApplyConfiguration(new PermissionModelConfiguration());
            modelBuilder.ApplyConfiguration(new CharacterPermissionGroupModelConfiguration());
            modelBuilder.ApplyConfiguration(new PermissionGroupModelConfiguration());
            modelBuilder.ApplyConfiguration(new PermissionGroupPermissionModelConfiguration());

            modelBuilder.ApplyConfiguration(new PermissionGroupModelDefaultData());

            modelBuilder.ApplyConfiguration(new JurisdictionModelConfiguration());
            modelBuilder.ApplyConfiguration(new FactionTaxRegistrationModelConfiguration());
            modelBuilder.ApplyConfiguration(new JurisdictionSettingModelConfiguration());

            modelBuilder.ApplyConfiguration(new PhoneModelConfiguration());
            modelBuilder.ApplyConfiguration(new PhoneContactModelConfiguration());
            modelBuilder.ApplyConfiguration(new PhoneMessageModelConfiguration());
            modelBuilder.ApplyConfiguration(new PhoneCallLogModelConfiguration());

            modelBuilder.ApplyConfiguration(new RadioModelConfiguration());
            modelBuilder.ApplyConfiguration(new RadioFrequencyModelConfiguration());
            modelBuilder.ApplyConfiguration(new RadioFrequencyFactionModelConfiguration());

            modelBuilder.ApplyConfiguration(new BankModelConfiguration());
            modelBuilder.ApplyConfiguration(new BankAccountModelConfiguration());
            modelBuilder.ApplyConfiguration(new BankAccountAccessModelConfiguration());
            modelBuilder.ApplyConfiguration(new BankTransactionModelConfiguration());
            modelBuilder.ApplyConfiguration(new BankBranchModelConfiguration());
            modelBuilder.ApplyConfiguration(new BankTellerModelConfiguration());
            modelBuilder.ApplyConfiguration(new BankCardModelConfiguration());
            modelBuilder.ApplyConfiguration(new BankPendingDepositModelConfiguration());

            modelBuilder.ApplyConfiguration(new PropertyModelConfiguration());
            modelBuilder.ApplyConfiguration(new PropertyDoorModelConfiguration());

            modelBuilder.ApplyConfiguration(new MapModelConfiguration());
            modelBuilder.ApplyConfiguration(new MapObjectModelConfiguration());
            modelBuilder.ApplyConfiguration(new MapObjectMaterialModelConfiguration());
            modelBuilder.ApplyConfiguration(new MapRemovedBuildingModelConfiguration());

            modelBuilder.ApplyConfiguration(new VehicleModelConfiguration());
            modelBuilder.ApplyConfiguration(new VehicleModelDefaultColorConfiguration());
            modelBuilder.ApplyConfiguration(new VehicleModelSpawnTypeModelConfiguration());
            modelBuilder.ApplyConfiguration(new VehicleModelSpawnTypeModelModelConfiguration());
            return modelBuilder;
        }
    }

}
