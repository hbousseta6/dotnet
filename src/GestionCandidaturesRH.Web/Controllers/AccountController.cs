using GestionCandidaturesRH.Web.Models;
using GestionCandidaturesRH.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace GestionCandidaturesRH.Web.Controllers;

/// <summary>Inscription (candidats), connexion et déconnexion.</summary>
public class AccountController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;

    public AccountController(UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager)
    {
        _userManager = userManager;
        _signInManager = signInManager;
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null) => View(new LoginViewModel { ReturnUrl = returnUrl });

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var resultat = await _signInManager.PasswordSignInAsync(model.Email, model.MotDePasse, model.SeSouvenir, lockoutOnFailure: true);
        if (resultat.IsLockedOut)
        {
            ModelState.AddModelError(string.Empty, "Compte verrouillé temporairement après plusieurs échecs.");
            return View(model);
        }
        if (!resultat.Succeeded)
        {
            ModelState.AddModelError(string.Empty, "E-mail ou mot de passe incorrect.");
            return View(model);
        }

        if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
            return Redirect(model.ReturnUrl);

        var user = await _userManager.FindByEmailAsync(model.Email);
        return user is not null && await _userManager.IsInRoleAsync(user, Roles.RH)
            ? RedirectToAction("Index", "Dashboard")
            : RedirectToAction("Index", "Offres");
    }

    [HttpGet]
    public IActionResult Register() => View(new RegisterViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var user = new ApplicationUser
        {
            UserName = model.Email,
            Email = model.Email,
            Nom = model.Nom.Trim(),
            Prenom = model.Prenom.Trim(),
            PhoneNumber = model.Telephone
        };

        var resultat = await _userManager.CreateAsync(user, model.MotDePasse);
        if (!resultat.Succeeded)
        {
            foreach (var erreur in resultat.Errors)
                ModelState.AddModelError(string.Empty, erreur.Description);
            return View(model);
        }

        // L'inscription publique crée toujours un compte Candidat (les comptes RH sont créés par l'administrateur)
        await _userManager.AddToRoleAsync(user, Roles.Candidat);
        await _signInManager.SignInAsync(user, isPersistent: false);
        TempData["Succes"] = "Bienvenue ! Votre compte candidat a été créé.";
        return RedirectToAction("Index", "Offres");
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    public IActionResult AccessDenied() => View();
}
