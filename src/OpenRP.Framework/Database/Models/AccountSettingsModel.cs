using OpenRP.Framework.Database.Entities;
using OpenRP.Framework.Features.AccountSettingsFeature.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OpenRP.Framework.Database.Models
{
    public class AccountSettingsModel : BaseModel
    {
        public ulong AccountId { get; set; }
        public AccountGraphicPreset AccountGraphicPreset { get; set; }
        public bool GlobalChatEnabled { get; set; }
        public bool NewbieChatEnabled { get; set; }

        /// <summary>Whether GTA SA's grass is shown. Null means on.</summary>
        public bool? GrassEnabled { get; set; }

        // Navigational Properties
        public AccountModel AccountModel { get; set; }

        // Constructor
        public AccountSettingsModel()
        {
            AccountGraphicPreset = AccountGraphicPreset.High;
            GlobalChatEnabled = true;
        }
    }
}
