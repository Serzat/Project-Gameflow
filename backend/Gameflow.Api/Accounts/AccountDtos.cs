using System.ComponentModel.DataAnnotations;

namespace Gameflow.Api.Accounts;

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

public class AccountResponse
{
    public string Id { get; set; } = "";
    public string Username { get; set; } = "";
    public string Email { get; set; } = "";
    public string Team { get; set; } = "";
    public IList<string> Roles { get; set; } = new List<string>();
}

public class TeamKiezenRequest
{
    [Required]
    [AllowedValues("beach", "winter", "cruise", "city")]
    public string Team { get; set; } = "";
}

public class TeamBezettingResponse
{
    public string ResortType { get; set; } = "";
    public int AantalSpelers { get; set; }
    public int Maximum { get; set; }
    public bool Vol { get; set; }
}