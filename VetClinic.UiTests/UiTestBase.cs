using System.Globalization;
using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Support.UI;
using Xunit;
namespace VetClinic.UiTests;

public abstract class UiTestBase : IClassFixture<AppFixture>, IDisposable
{
    protected readonly IWebDriver Driver;
    protected readonly WebDriverWait Wait;

    protected UiTestBase()
    {
        var options = new ChromeOptions();
        if (Environment.GetEnvironmentVariable("UI_HEADED") != "1") options.AddArgument("--headless=new");
        options.AddArgument("--window-size=1280,900");
        options.AddArgument("--lang=uk");
        Driver = new ChromeDriver(options);
        Wait = new WebDriverWait(Driver, TimeSpan.FromSeconds(10));
    }

    public void Dispose() => Driver.Quit();

    protected void Open(string path) => Driver.Navigate().GoToUrl(AppFixture.BaseUrl + path);

    protected IWebElement WaitFor(By by) =>
        Wait.Until(d =>
        {
            var found = d.FindElements(by);
            return found.Count > 0 && found[0].Displayed ? found[0] : null;
        })!;

    protected string WaitForText(By by) =>
        Wait.Until(d =>
        {
            var found = d.FindElements(by);
            return found.Count > 0 && found[0].Text.Length > 0 ? found[0].Text : null;
        })!;

    protected void Type(string fieldName, string text)
    {
        var input = Driver.FindElement(By.Name(fieldName));
        input.Clear();
        input.SendKeys(text);
    }

    protected void Choose(string fieldName, string visibleText) =>
        new SelectElement(Driver.FindElement(By.Name(fieldName))).SelectByText(visibleText);

    protected void SetDateTime(string fieldName, DateTime value)
    {
        var input = Driver.FindElement(By.Name(fieldName));
        var text = value.ToString("yyyy-MM-dd'T'HH:mm", CultureInfo.InvariantCulture);
        ((IJavaScriptExecutor)Driver).ExecuteScript("arguments[0].value = arguments[1];", input, text);
    }

    protected void Save() => Driver.FindElement(By.Id("save-button")).Click();

    protected static string Unique(string prefix) => $"{prefix} {Guid.NewGuid().ToString("N")[..6]}";

    protected IWebElement Row(string cellText) =>
        WaitFor(By.XPath($"//table[@id='items']//tr[td[normalize-space()='{cellText}']]"));

    protected bool RowExists(string cellText) =>
        Driver.FindElements(By.XPath($"//table[@id='items']//tr[td[normalize-space()='{cellText}']]")).Count > 0;

    protected string CreateOwner(string? name = null, string phone = "+380501234567")
    {
        name ??= Unique("Власник");
        Open("/Owners/Create");
        Type("FullName", name);
        Type("Phone", phone);
        Save();
        WaitFor(By.Id("success-message"));
        return name;
    }

    protected string CreatePet(string ownerName)
    {
        var name = Unique("Барсік");
        Open("/Pets/Create");
        Type("Name", name);
        Type("Species", "Собака");
        Choose("OwnerId", ownerName);
        Save();
        WaitFor(By.Id("success-message"));
        return name;
    }

    protected string CreateVet()
    {
        var name = Unique("Лікар");
        Open("/Vets/Create");
        Type("FullName", name);
        Type("Specialization", "Терапевт");
        Save();
        WaitFor(By.Id("success-message"));
        return name;
    }

    protected void BookVisit(string petName, string vetName, DateTime start, string price = "500")
    {
        Open("/Visits/Create");
        Choose("PetId", petName);
        Choose("VetId", vetName);
        SetDateTime("Start", start);
        Type("Price", price);
        Save();
    }

    protected static DateTime Tomorrow(int hour, int minute = 0) =>
        DateTime.Today.AddDays(1).AddHours(hour).AddMinutes(minute);
}
