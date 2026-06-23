using ECommerce.Application.DTOs.User;
using ECommerce.Application.Interface.Service;
using ECommerce.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

public class UsersController : Controller
{
    private readonly IIdentityService _identityService;
    private readonly IUserService _userService;

    public UsersController(IIdentityService identityService, IUserService userService)
    {
        _identityService = identityService;
        _userService = userService;
    }

    [HttpGet("Manage/Users")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Manage()
    {
        var users = await _userService.GetAllUsersAsync();
        if (users == null) return NotFound();

        return View(users);
    }

    [HttpGet]
    [Authorize(Roles = "Admin")]
    public IActionResult Create()
    {
        return PartialView();
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create(CreateUserDto model)
    {
        if (!ModelState.IsValid)
        {
            return PartialView(model);
        }

        try
        {
            string identityRoleName = model.RoleId switch
            {
                1 => "Admin",
                2 => "Customer",
                _ => "Customer"
            };

            var success = await _identityService.RegisterAsync(
                model.UserName, model.Email, model.Password,
                model.FirstNameAr, model.MiddleNameAr, model.LastNameAr,
                model.FirstNameEn, model.MiddleNameEn, model.LastNameEn,
                model.Phone, model.RoleId, identityRoleName
            );

            if (success)
            {
                TempData["AlertTitle"] = "Success!";
                TempData["AlertMessage"] = "The user account has been created successfully.";
                TempData["AlertType"] = "success";

                return Json(new { success = true, message = "User was added successfully!" });
            }

            TempData["AlertTitle"] = "Registration Failed";
            TempData["AlertMessage"] = "Registration rejected by identity rules.";
            TempData["AlertType"] = "error";


            return PartialView(model);
        }
        catch (ApplicationException ex)
        {
            ViewBag.AlertTitle = "Validation Error";
            ViewBag.AlertMessage = ex.Message;
            ViewBag.AlertType = "error";

            return PartialView(model);
        }
        catch (Exception)
        {
            ViewBag.AlertTitle = "Server Error";
            ViewBag.AlertMessage = "Something went wrong on our end. Please try again later.";
            ViewBag.AlertType = "error";

            return PartialView(model);
        }
    }

    [HttpGet]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(int id)
    {
        var user = await _userService.GetAllUsersAsync();
        var selectedUser = user?.FirstOrDefault(u => u.Id == id);

        if (selectedUser == null) return NotFound();

        var primaryRole = selectedUser.UserRoles?.FirstOrDefault()?.Role;

        var model = new UpdateUserDto
        {
            Id = selectedUser.Id,
            FirstNameEn = selectedUser.FirstNameEn,
            MiddleNameEn = selectedUser.MiddleNameEn,
            LastNameEn = selectedUser.LastNameEn,
            FirstNameAr = selectedUser.FirstNameAr,
            MiddleNameAr = selectedUser.MiddleNameAr,
            LastNameAr = selectedUser.LastNameAr,
            Email = selectedUser.Email,
            Phone = selectedUser.Phone,
            RoleId = primaryRole?.Id,
            IsActive = selectedUser.IsActive,
            IsEmailVerified = selectedUser.IsEmailVerified
        };

        return PartialView(model);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(UpdateUserDto model)
    {
        if (!ModelState.IsValid)
        {
            return PartialView(model);
        }

        try
        {
            await _userService.UpdateUserInfo(model);

            TempData["AlertTitle"] = "Updated!";
            TempData["AlertMessage"] = "User profile updates applied successfully.";
            TempData["AlertType"] = "success";

            return Json(new { success = true, message = "User information updated successfully!" });
        }
        catch (ApplicationException ex)
        {
            ViewBag.AlertTitle = "Update Error";
            ViewBag.AlertMessage = ex.Message;
            ViewBag.AlertType = "error";

            return PartialView(model);
        }
        catch (Exception)
        {
            ViewBag.AlertTitle = "Server Error";
            ViewBag.AlertMessage = "Something went wrong on our end. Please try again later.";
            ViewBag.AlertType = "error";

            return PartialView(model);
        }
    }

    [HttpPost("Manage/Users/Delete/{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        try
        {
            var success = await _identityService.DeleteAsync(id);
            if (success)
            {
                TempData["AlertTitle"] = "Deleted!";
                TempData["AlertMessage"] = "The user account status updated successfully.";
                TempData["AlertType"] = "success";

                return Json(new { success = true, message = "User account was modified successfully." });
            }

            TempData["AlertTitle"] = "Action Denied";
            TempData["AlertMessage"] = "Could not locate the targeted user record.";
            TempData["AlertType"] = "error";

            return Json(new { success = false, message = "Could not locate the targeted user record." });
        }
        catch (Exception ex)
        {
            TempData["AlertTitle"] = "Error";
            TempData["AlertMessage"] = $"An error occurred: {ex.Message}";
            TempData["AlertType"] = "error";

            return Json(new { success = false, message = $"An error occurred: {ex.Message}" });
        }
    }
}