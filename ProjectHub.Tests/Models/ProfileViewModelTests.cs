using System.ComponentModel.DataAnnotations;
using ProjectHub.Web.Models;
using Xunit;

namespace ProjectHub.Tests.Models;

public class ProfileViewModelTests
{
    [Fact]
    public void Validate_ReturnsErrorsWhenRequiredPasswordFieldsAreMissing()
    {
        var model = new ProfileViewModel();
        var results = Validate(model);

        Assert.Contains(results, result => result.MemberNames.Contains(nameof(ProfileViewModel.CurrentPassword)));
        Assert.Contains(results, result => result.MemberNames.Contains(nameof(ProfileViewModel.NewPassword)));
        Assert.Contains(results, result => result.MemberNames.Contains(nameof(ProfileViewModel.ConfirmNewPassword)));
    }

    [Fact]
    public void Validate_ReturnsErrorWhenPasswordConfirmationDoesNotMatch()
    {
        var model = new ProfileViewModel
        {
            CurrentPassword = "Current123!",
            NewPassword = "NewPassword123!",
            ConfirmNewPassword = "Different123!"
        };

        var results = Validate(model);

        Assert.Contains(results, result => result.MemberNames.Contains(nameof(ProfileViewModel.ConfirmNewPassword)));
    }

    private static List<ValidationResult> Validate(ProfileViewModel model)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(model, new ValidationContext(model), results, validateAllProperties: true);
        return results;
    }
}
