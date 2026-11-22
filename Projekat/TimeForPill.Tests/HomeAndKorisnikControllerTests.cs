using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Moq;
using TimeForPill.Controllers;
using TimeForPill.Data;
using TimeForPill.Models;

namespace TimeForPill.Tests;

[TestClass]
public class HomeAndKorisnikControllerTests : UnitTestBase
{
    [TestMethod]
    public async Task HomeController_UnauthenticatedUser_RedirectsToLogin()
    {
        var controller = CreateHomeController(null, isAuthenticated: false);

        var result = await controller.Index() as RedirectToActionResult;

        Assert.AreEqual("Login", result!.ActionName);
        Assert.AreEqual("Account", result.ControllerName);
    }

    [DataTestMethod]
    [DynamicData(nameof(HomeUsers), DynamicDataSourceType.Method)]
    public async Task HomeController_AuthenticatedUser_RedirectsToRoleHome(ApplicationUser user, string controllerName)
    {
        var controller = CreateHomeController(user, isAuthenticated: true);

        var result = await controller.Index() as RedirectToActionResult;

        Assert.AreEqual("Home", result!.ActionName);
        Assert.AreEqual(controllerName, result.ControllerName);
    }

    [TestMethod]
    public void HomeController_PrivacyAndError_ReturnViewsWithTraceId()
    {
        var controller = CreateHomeController(null, isAuthenticated: false);
        controller.HttpContext.TraceIdentifier = "trace-123";

        var privacy = controller.Privacy();
        var error = controller.Error() as ViewResult;

        Assert.IsInstanceOfType(privacy, typeof(ViewResult));
        Assert.AreEqual("trace-123", ((ErrorViewModel)error!.Model!).RequestId);
    }

    [DataTestMethod]
    [DynamicData(nameof(KorisnikEditRoutes), DynamicDataSourceType.Method)]
    public async Task KorisniksController_Edit_RoutesToControllerForConcreteRole(
        ApplicationUser user, string expectedController)
    {
        await using var context = CreateContext();
        context.Add(user);
        await context.SaveChangesAsync();

        var result = await new KorisniksController(context).Edit(user.Id) as RedirectToActionResult;

        Assert.AreEqual(expectedController, result!.ControllerName);
    }

    [TestMethod]
    public Task KorisniksController_Create_RoutesToPatientController()
    {
        using var context = CreateContext();

        var result = new KorisniksController(context).Create() as RedirectToActionResult;

        Assert.AreEqual("Pacijents", result!.ControllerName);
        return Task.CompletedTask;
    }

    [TestMethod]
    public async Task KorisniksController_DetailsAndDelete_ReturnRequestedPatient()
    {
        await using var context = CreateContext();
        var patient = CreatePatient("patient-1");
        context.Add(patient);
        await context.SaveChangesAsync();
        var controller = new KorisniksController(context);

        var details = await controller.Details(patient.Id) as ViewResult;
        var delete = await controller.Delete(patient.Id) as ViewResult;

        Assert.AreEqual(patient.Id, ((ApplicationUser)details!.Model!).Id);
        Assert.AreEqual(patient.Id, ((ApplicationUser)delete!.Model!).Id);
    }

    [TestMethod]
    public async Task KorisniksController_MissingIds_ReturnNotFoundOrRedirect()
    {
        await using var context = CreateContext();
        var controller = new KorisniksController(context);

        Assert.IsInstanceOfType(await controller.Details(null), typeof(NotFoundResult));
        Assert.IsInstanceOfType(await controller.Edit("missing"), typeof(NotFoundResult));
        Assert.IsInstanceOfType(await controller.Delete("missing"), typeof(NotFoundResult));
        Assert.IsInstanceOfType(await controller.DeleteConfirmed("missing"), typeof(RedirectToActionResult));
    }

    public static IEnumerable<object[]> HomeUsers()
    {
        yield return [CreatePatient("patient"), "Pacijent"];
        yield return [new Ljekar { Ime = "Doktor", Prezime = "Kovac" }, "Ljekar"];
        yield return [new Administrator { Ime = "Admin", Prezime = "Kovac" }, "Admin"];
    }

    public static IEnumerable<object[]> KorisnikEditRoutes()
    {
        yield return [CreatePatient("patient"), "Pacijents"];
        yield return [new Ljekar { Id = "doctor", Ime = "Doktor", Prezime = "Kovac" }, "Ljekars"];
        yield return [new Administrator { Id = "admin", Ime = "Admin", Prezime = "Kovac" }, "Administrators"];
    }

    private static global::TimeForPill.HomeController CreateHomeController(
        ApplicationUser? user,
        bool isAuthenticated)
    {
        var store = new Mock<IUserStore<ApplicationUser>>();
        var manager = new Mock<UserManager<ApplicationUser>>(
            store.Object, null!, null!, null!, null!, null!, null!, null!, null!);
        manager.Setup(service => service.GetUserAsync(It.IsAny<ClaimsPrincipal>()))
            .ReturnsAsync(user);
        var identity = isAuthenticated
            ? new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, "id")], "Test")
            : new ClaimsIdentity();
        var controller = new global::TimeForPill.HomeController(manager.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(identity)
                }
            }
        };

        return controller;
    }

    private static ApplicationDbContext CreateContext() => new(
        new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options);

    private static Pacijent CreatePatient(string id) => new()
    {
        Id = id,
        UserName = "patient@example.test",
        Email = "patient@example.test",
        Ime = "Amina",
        Prezime = "Kovac",
        DatumRodjenja = new DateTime(1990, 1, 1),
        Spol = Spol.Zensko,
        KontaktOsoba = null!
    };
}
