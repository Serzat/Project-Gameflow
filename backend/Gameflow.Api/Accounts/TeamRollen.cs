namespace Gameflow.Api.Accounts;

// De drie rollen binnen een team. Elke rol komt één keer per team voor.
// Bewust een aparte klasse naast Roles: dit zijn geen Identity-rollen.
public static class TeamRollen
{
    public const string ResortManager = "manager";
    public const string Finance = "finance";
    public const string People = "people";

    public static readonly string[] Alle = [ResortManager, Finance, People];
}
