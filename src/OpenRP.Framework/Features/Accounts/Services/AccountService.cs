using Microsoft.EntityFrameworkCore;
using OpenRP.Framework.Database;
using OpenRP.Framework.Database.Models;
using OpenRP.Framework.Features.Accounts.Components;
using OpenRP.Framework.Features.Accounts.Enums;
using OpenRP.Framework.Shared.ServerEvents.Entities.EventArgs;
using OpenRP.Framework.Shared.ServerEvents.Services;
using SampSharp.Entities.SAMP;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OpenRP.Framework.Features.Accounts.Services
{
    public class AccountService : IAccountService
    {
        private const string AlreadyLoggedInError = "This account is already logged in. If you just disconnected or the server restarted, try again in a few minutes.";

        private BaseDataContext _dataContext;
        private IServerEventAggregator _serverEventAggregator;
        private readonly IAccountSessionService _accountSessionService;

        public AccountService(BaseDataContext context, IServerEventAggregator serverEventAggregator, IAccountSessionService accountSessionService)
        {
            _dataContext = context;
            _serverEventAggregator = serverEventAggregator;
            _accountSessionService = accountSessionService;
        }

        public bool DoesAccountExist(string username)
        {
            if (_dataContext.Accounts.Any(a => a.Username == username))
            {
                return true;
            }
            return false;
        }

        public AccountModel? GetAccountByUsername(string username)
        {
            return _dataContext.Accounts.FirstOrDefault(a => a.Username == username);
        }

        public AccountModel? GetAccountById(ulong accountId)
        {
            return _dataContext.Accounts.FirstOrDefault(a => a.Id == accountId);
        }

        public List<AccountModel>? GetAccountsByCharacterName(string characterName)
        {
            if (characterName.Contains("_"))
            {
                string[] names = characterName.Split('_');
                if (names.Length == 2)
                {
                    return _dataContext.Characters
                        .Include(a => a.Account)
                        .Where(a => a.FirstName == names[0] 
                            && a.LastName == names[1])
                        .Select(i => i.Account)
                        .ToList();
                }
            }
            return null;
        }

        public bool CheckPassword(string username, string password)
        {
            if (DoesAccountExist(username))
            {
                AccountModel account = GetAccountByUsername(username);

                if (BCrypt.Net.BCrypt.Verify(password, account.Password))
                {
                    return true;
                }
            }
            return false;
        }

        public async Task<string?> LoginPlayer(Player player, string username)
        {
            AccountModel? accountModel = GetAccountByUsername(username);
            if (accountModel == null)
            {
                return "This account doesn't exist.";
            }
            if (!_accountSessionService.TryClaimSession(accountModel.Id))
            {
                return AlreadyLoggedInError;
            }

            Account accountComponent = player.AddComponent<Account>(accountModel);

            var eventArgs = new OnAccountLoggedInEventArgs
            {
                Player = player,
                Account = accountComponent
            };
            await _serverEventAggregator.PublishAsync(eventArgs);
            return null;
        }

        public AccountCreationResult CreateAccount(Player player, string username, string password)
        {
            AccountCreation? accountCreation = player.GetComponent<AccountCreation>();
            if (accountCreation == null)
            {
                return AccountCreationResult.Failed;
            }

            AccountModel createdAccount = new AccountModel();
            createdAccount.Username = accountCreation.Account.Username;
            createdAccount.Password = accountCreation.Account.Password;

            AccountCreationResult result = SaveNewAccount(createdAccount);
            if (result == AccountCreationResult.Created)
            {
                player.DestroyComponents<AccountCreation>();
            }
            return result;
        }

        private AccountCreationResult SaveNewAccount(AccountModel account)
        {
            _dataContext.Accounts.Add(account);
            try
            {
                return _dataContext.SaveChanges() > 0 ? AccountCreationResult.Created : AccountCreationResult.Failed;
            }
            catch (DbUpdateException)
            {
                // Don't let the next SaveChanges on this context try the insert again.
                _dataContext.Entry(account).State = EntityState.Detached;

                // The unique index on Username refused it: another server or a website took the name meanwhile.
                // Checked this way so the Framework doesn't depend on one database driver's error codes.
                if (DoesAccountExist(account.Username))
                {
                    return AccountCreationResult.UsernameTaken;
                }
                throw;
            }
        }
    }
}
