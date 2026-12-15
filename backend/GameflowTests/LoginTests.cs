using Gameflow.Api.Accounts;
using Gameflow.Api.Data;
using Gameflow.Api.Dtos;
using Gameflow.Api.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
namespace GameflowTests;

public class LoginTests {
    private static async Task<UserManager<User>> MaakUserManager()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<GameflowDb>(o => o.UseInMemoryDatabase($"TestDb_{Guid.NewGuid()}"));

        services.AddIdentity<User, IdentityRole>(o =>
            {
                o.User.RequireUniqueEmail = true;
                o.Password.RequiredLength = 8;
                o.Password.RequireDigit = false;
                o.Password.RequireLowercase = false;
                o.Password.RequireUppercase = false;
                o.Password.RequireNonAlphanumeric = false;
            })
            .AddEntityFrameworkStores<GameflowDb>();

        var sp = services.BuildServiceProvider().CreateScope().ServiceProvider;
        await sp.GetRequiredService<RoleManager<IdentityRole>>().CreateAsync(new IdentityRole(Roles.Speler));

        return sp.GetRequiredService<UserManager<User>>();
    }
    
    //Registreer gebruiker
    public static async Task<IResult> Signup(SignupRequest request, UserManager<User> userManager)
    {
        var user = new User
        {
            UserName = request.Email,
            Email = request.Email,
            DisplayName = request.Username.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        var result = await userManager.CreateAsync(user, request.Password);

        if (!result.Succeeded)
        {
            var errors = result.Errors
                .GroupBy(e => e.Code)
                .ToDictionary(g => g.Key, g => g.Select(e => e.Description).ToArray());

            return Results.ValidationProblem(errors);
        }

        // Iedereen die zich zelf registreert is een speler
        await userManager.AddToRoleAsync(user, Roles.Speler);

        var roles = await userManager.GetRolesAsync(user);

        return Results.Ok(new AccountResponse(user.Id, user.DisplayName, user.Email!, user.Team, user.TeamRol, roles));
    }
    
    //Delete gebruiker
    public static async Task<IResult> Delete(string id, UserManager<User> userManager) {
        var user = await userManager.FindByIdAsync(id);

        if (user == null) {
            return Results.NotFound();
        }
        
        await userManager.DeleteAsync(user);
        return Results.Ok(new { message = "User verwijderd"});
    }

    [Fact]
    public async Task TestSignUp() {
        //Arrange
        var userManager = await MaakUserManager();
        var signup = new SignupRequest {
            //max lengte 30, min lengte 3
            Username = "TestUser",
            
            //max lengte 100
            Email = "testuser@gmail.com",
            
            //max lengte 100, min lengte 8
            Password = "TestUserPassword"
        };

        //Act
        var getSignUp = await Signup(signup, userManager);
        
        //Assert
        var ok = Assert.IsType<Ok<AccountResponse>>(getSignUp, exactMatch: false);
        Assert.NotNull(ok.Value);
        Assert.Equal("TestUser", ok.Value.Username);
        Assert.Equal("testuser@gmail.com", ok.Value.Email);

    }
}