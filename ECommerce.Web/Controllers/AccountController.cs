using ECommerce.Application.Interface.Service;
using ECommerce.Web.Models.ViewModels.Account;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

public class AccountController : Controller
{
    private readonly IIdentityService _identityService;
    public AccountController(IIdentityService identityService)
    {
        _identityService = identityService;
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Register()
    {
        if (User.Identity != null && User.Identity.IsAuthenticated)
        {
            return RedirectToAction("AccessDenied");
        }
        return View();
    }
    [HttpPost]
    [AllowAnonymous]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        try
        {
            var result = await _identityService.RegisterAsync(
                model.Username, model.Email, model.Password,
                model.FirstNameAr, model.MiddleNameAr, model.LastNameAr,
                model.FirstNameEn, model.MiddleNameEn, model.LastNameEn,
                model.Phone, 2, "Customer");

            if (result)
            {
                TempData["AlertTitle"] = "Success!";
                TempData["AlertMessage"] = "Your account has been created successfully.";
                TempData["AlertType"] = "success";

                return RedirectToAction("Login");
            }

            TempData["AlertTitle"] = "Registration Failed";
            TempData["AlertMessage"] = "An unknown error occurred during registration.";
            TempData["AlertType"] = "error";
            return View(model);
        }
        catch (ApplicationException ex)
        {
            TempData["AlertTitle"] = "Oops...";
            TempData["AlertMessage"] = ex.Message;
            TempData["AlertType"] = "error";

            return View(model);
        }
        catch (Exception)
        {
            TempData["AlertTitle"] = "Server Error";
            TempData["AlertMessage"] = "Something went wrong on our end. Please try again later.";
            TempData["AlertType"] = "error";

            return View(model);
        }
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login(string returnUrl = null)
    {
        if (User.Identity != null && User.Identity.IsAuthenticated)
        {
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return RedirectToAction("AccessDenied");
        }
        ViewBag.ReturnUrl = returnUrl;
        return View();
    }

    [HttpPost]
    [AllowAnonymous]
    public async Task<IActionResult> Login(LoginViewModel model, string returnUrl = null)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.ReturnUrl = returnUrl;
            return View(model);
        }

        try
        {
            var result = await _identityService.LoginAsync(model.Email, model.Password, model.RememberMe);

            if (result)
            {
                if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                {
                    return Redirect(returnUrl);
                }

                bool isAdmin = await _identityService.IsInRoleByEmailAsync(model.Email, "Admin");
                if (isAdmin)
                {
                    return RedirectToAction("Dashboard", "Home");
                }

                return RedirectToAction("Home", "Home");
            }

            ModelState.AddModelError(string.Empty, "Invalid login attempt. Please Try Again");
            ViewBag.ReturnUrl = returnUrl;
            return View(model);
        }
        catch (Exception e)
        {
            ModelState.AddModelError(string.Empty, e.Message);
            ViewBag.ReturnUrl = returnUrl;
            return View(model);
        }
    }

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await _identityService.LogoutAsync();
        return RedirectToAction("Login");
    }
    [HttpGet]
    public IActionResult AccessDenied()
    {
        if (User.Identity != null && User.Identity.IsAuthenticated)
        {
            TempData["AlertTitle"] = "Access Denied";
            TempData["AlertMessage"] = "You do not have permission to access this page";
            TempData["AlertType"] = "error";

            if (User.IsInRole("Admin"))
            {
                return RedirectToAction("Dashboard", "Home");
            }

            return RedirectToAction("Home", "Home");
        }

        TempData["AlertTitle"] = "Authentication Required";
        TempData["AlertMessage"] = "Please log in to access this page.";
        TempData["AlertType"] = "warning";
        return RedirectToAction("Login");
    }
}