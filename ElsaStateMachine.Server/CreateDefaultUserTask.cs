using Elsa.Common;
using Elsa.Identity.Contracts;
using Elsa.Identity.Entities;
using Elsa.Identity.Models;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace ElsaStateMachine.Server;

public class CreateDefaultUserTask : IStartupTask
{
    private readonly IUserStore _userStore;
    private readonly IRoleStore _roleStore;
    private readonly ISecretHasher _secretHasher;

    public CreateDefaultUserTask(IUserStore userStore, IRoleStore roleStore, ISecretHasher secretHasher)
    {
        _userStore = userStore;
        _roleStore = roleStore;
        _secretHasher = secretHasher;
    }

    public int Order => 0;

    public async Task ExecuteAsync(CancellationToken cancellationToken)
    {
        // 1. Ensure Administrator Role exists with full permissions
        var roles = await _roleStore.FindManyAsync(new RoleFilter(), cancellationToken);
        var adminRole = roles.FirstOrDefault(x => x.Name == "Administrator");
        if (adminRole == null)
        {
            adminRole = new Role
            {
                Id = Guid.NewGuid().ToString(),
                Name = "Administrator",
                Permissions = new[] { "*" }
            };
            await _roleStore.SaveAsync(adminRole, cancellationToken);
        }

        // 2. Ensure admin User exists
        var user = await _userStore.FindAsync(new UserFilter { Name = "admin" }, cancellationToken);
        if (user == null)
        {
            var hashedPassword = _secretHasher.HashSecret("password");
            user = new User
            {
                Id = Guid.NewGuid().ToString(),
                Name = "admin",
                HashedPassword = Convert.ToBase64String(hashedPassword.Secret),
                HashedPasswordSalt = Convert.ToBase64String(hashedPassword.Salt),
                Roles = new[] { "Administrator" }
            };
            await _userStore.SaveAsync(user, cancellationToken);
        }
    }
}
