# Accounts

Registering and logging in. An account can be logged in only once, on one server, at a time.

## How to use it

There are no commands. Players register and log in from the [main menu](main-menu.md) dialogs.

## How it works

1. **Registering:**
   - a username of 3 to 24 letters, numbers or underscores, not taken yet in any letter case;
   - a password, entered twice.

   The password is stored as a **BCrypt** hash. **Why:** a leaked database doesn't reveal passwords.

   The `Accounts` table has a unique index on `Username`, so the database itself refuses a second account with the same name ("Bob" and "bob" count as the same). If someone takes the name while the player is still registering, the player sees "Username Already Taken" and picks another. **Why:** several servers, and other tools such as a website, can create accounts in the same database, so a check in code alone can't stop two of them racing.
2. **Logging in.** The username and password are checked, then the login is **claimed**. If the account is online somewhere else, the login is refused.
3. **After login,** the `Account` component goes on the player, and [`OnAccountLoggedIn`](../server-events.md) is published. The main menu then opens the character selection.

**Why one login per account:** servers share one database, and a character must only be loaded and saved by one server at a time. See [Sessions](../persistence/sessions.md).

## Known limitations

- `Level` and `Experience` on accounts are stored, but not used yet.
- **Older usernames** may break the rules. Only registering checks them, so such accounts still log in.

## Upgrading a host

The unique index needs a migration, and it fails if the `Accounts` table already has usernames that clash in letter case or are longer than 24 characters. Find and rename those first:

```sql
-- usernames that clash in any letter case
SELECT LOWER(Username), COUNT(*) FROM Accounts GROUP BY LOWER(Username) HAVING COUNT(*) > 1;
-- usernames too long for varchar(24)
SELECT Id, Username FROM Accounts WHERE CHAR_LENGTH(Username) > 24;
```

## Deep dive

- **Code:** `Features/Accounts/`. The username rules are in `Helpers/UsernameRules.cs`.
- **Components:** `Account` and `AccountCreation`, both on the player.
- **Services:**
  - `IAccountService`: check, create and log in;
  - `IAccountSessionService`: claim, release and refresh logins;
  - `IAccountDialogService`: the dialogs.
- **System:** `AccountSessionSystem`:
  - releases the login on disconnect;
  - refreshes logins every 30 seconds;
  - releases all logins on shutdown.
- **Table:** [`Accounts`](../database.md#accounts-accountmodel).

Want more? → [Sessions and logins](../persistence/sessions.md) · [Characters](characters.md)
