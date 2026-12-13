using A98M.Infrastructure.Accounts;
using A98M.Web.Areas.Admin.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace A98M.Web.Areas.Admin.Controllers;

[Area("Admin")]
public sealed class AccountController(SignInManager<IdentityUser> signIn, UserManager<IdentityUser> users) : Controller
{
    [AllowAnonymous]
    [HttpGet]
    public IActionResult Login(string? returnUrl) => View(new LoginInput { ReturnUrl = SafeReturnUrl(returnUrl) });

    [AllowAnonymous]
    [HttpPost]
    public async Task<IActionResult> Login(LoginInput input)
    {
        input.ReturnUrl = SafeReturnUrl(input.ReturnUrl);
        if (!ModelState.IsValid)
            return View(input);

        var user = await users.FindByNameAsync(input.UserName);
        if (user is not null)
        {
            var result = await signIn.CheckPasswordSignInAsync(user, input.Password, lockoutOnFailure: true);
            if (result.Succeeded && await users.IsInRoleAsync(user, AccountsServices.AdminRole))
            {
                await signIn.SignInAsync(user, isPersistent: false);
                return LocalRedirect(input.ReturnUrl ?? Url.Action("Index", "Home", new { area = "Admin" })!);
            }
        }

        ModelState.AddModelError(string.Empty, "Invalid username or password.");
        return View(input);
    }

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await signIn.SignOutAsync();
        return RedirectToAction(nameof(Login), new { area = "Admin" });
    }

    private string? SafeReturnUrl(string? returnUrl) => Url.IsLocalUrl(returnUrl) ? returnUrl : null;
}

