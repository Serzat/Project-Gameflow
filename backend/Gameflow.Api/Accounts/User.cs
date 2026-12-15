using Microsoft.AspNetCore.Identity;

namespace Gameflow.Api.Accounts;

public class User : IdentityUser
{
    public string DisplayName { get; set; } = "";

    public string Team { get; set; } = "";

    // Rol binnen het team: "manager", "finance" of "people" ("" = nog geen rol).
    // Dit is geen Identity-rol: die blijven Speler en Spelbegeleider.
    public string TeamRol { get; set; } = "";

    public DateTime CreatedAt { get; set; }
}