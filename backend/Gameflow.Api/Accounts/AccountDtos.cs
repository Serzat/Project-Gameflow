using System.ComponentModel.DataAnnotations;

namespace Gameflow.Api.Accounts;

// Wat de frontend stuurt bij registreren.
// Het team zit hier niet meer in: dat kiest de speler later op het startscherm.
public class SignupRequest
{
    [Required]
    [StringLength(30, MinimumLength = 3)]
    public string Username { get; set; } = "";

    [Required]
    [EmailAddress]
    [StringLength(100)]
    public string Email { get; set; } = "";

    [Required]
    [StringLength(100, MinimumLength = 8)]
    public string Password { get; set; } = "";
}

// Wat de backend terugstuurt over een gebruiker (zonder wachtwoord!)
public record AccountResponse(string Id, string Username, string Email, string Team, string TeamRol, IList<string> Roles);

// Wat de frontend stuurt als een speler een team en een rol kiest op het startscherm
public class TeamKiezenRequest
{
    [Required]
    [AllowedValues("beach", "winter", "cruise", "city")]
    public string Team { get; set; } = "";

    [Required]
    [AllowedValues(TeamRollen.ResortManager, TeamRollen.Finance, TeamRollen.People)]
    public string TeamRol { get; set; } = "";
}

// Hoeveel spelers er al in een team zitten en welke rollen al gekozen zijn (voor het startscherm)
public record TeamBezettingResponse(string ResortType, int AantalSpelers, int Maximum, bool Vol, IList<string> BezetteRollen);

// Een speler zoals de spelbegeleider hem ziet (voor de Host-pagina)
public record SpelerResponse(string Id, string Username, string Email, string Team, string TeamRol);