using OpenRP.Framework.Database.Models;
using OpenRP.Framework.Database;
using OpenRP.Framework.Features.Items.Components;
using OpenRP.Framework.Features.Items.Entities;
using OpenRP.Framework.Features.Items.Services;
using SampSharp.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using OpenRP.Framework.Features.Inventories.Entities;
using OpenRP.Framework.Features.Inventories.Components;
using OpenRP.Framework.Features.Inventories.Helpers;
using Microsoft.EntityFrameworkCore;
using OpenRP.Framework.Shared.BaseManager.Helpers;
using Microsoft.Extensions.Logging;

namespace OpenRP.Framework.Features.Inventories.Services
{
    public class InventoryManager : BaseManager<InventoryModel, Inventory>, IInventoryManager
    {
        /// <summary>
        /// Room inside a wallet or other container item given by an admin. Bills weigh about a gram, so this is plenty.
        /// </summary>
        private const uint ItemInventoryMaxWeightInGrams = 500;

        public InventoryManager(BaseDataContext dataContext, IEntityManager entityManager, ILogger<InventoryManager> logger)
            : base(dataContext, entityManager, logger) { }

        public Inventory CreateInventory(string inventoryName, uint? maxWeightInGrams)
        {
            return CreateAndLoad(new InventoryModel { Name = inventoryName, MaxWeight = maxWeightInGrams });
        }

        public Inventory? LoadInventory(ulong inventoryId)
        {
            return LoadById(inventoryId);
        }

        public bool AddItemWithOwnInventory(Inventory inventory, Item item)
        {
            if (!item.IsItemInventory() || !inventory.DoesItemFit(item, 1))
            {
                return false;
            }

            Inventory itemInventory = CreateInventory(item.GetName(), ItemInventoryMaxWeightInGrams);
            ItemAdditionalData additionalData = ItemAdditionalData.Parse(string.Empty);
            additionalData.SetString(InventoryItem.InventoryKey, itemInventory.GetId().ToString());
            return inventory.AddItem(item, 1, additionalData);
        }

        protected override DbSet<InventoryModel> GetDbSet() => _dataContext.Inventories;

        protected override Guid EntityTypeKey => InventoryEntities.InventoryType;

        protected override InventoryModel GetModelFromComponent(Inventory component)
        {
            return component.GetRawInventoryModel();
        }
    }
}
