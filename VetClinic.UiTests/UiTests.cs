using OpenQA.Selenium;
using Xunit;

namespace VetClinic.UiTests;

public class UiTests : UiTestBase
{
    [Fact]
    public void Home_Opens_ShowsTitleAndMenu()
    {
        Open("/");

        Assert.Contains("Ветклініка", Driver.Title);
        Assert.Equal("Запис до ветеринарної клініки", WaitFor(By.TagName("h1")).Text);
        Assert.Equal(5, Driver.FindElements(By.CssSelector("nav a")).Count);
    }

    [Fact]
    public void Navigation_MenuLinks_OpenEachSection()
    {
        Open("/");
        var sections = new[]
        {
            ("nav-owners", "Власники"),
            ("nav-pets", "Тварини"),
            ("nav-vets", "Лікарі"),
            ("nav-visits", "Візити"),
        };

        foreach (var (linkId, heading) in sections)
        {
            Driver.FindElement(By.Id(linkId)).Click();
            Wait.Until(d => d.FindElement(By.TagName("h1")).Text == heading);
        }
    }

    [Fact]
    public void Owner_Create_AppearsInListWithSuccessMessage()
    {
        var name = Unique("Власник");
        Open("/Owners/Create");
        Type("FullName", name);
        Type("Phone", "+380501234567");
        Save();

        Assert.Equal("Запис додано", WaitFor(By.Id("success-message")).Text);
        Assert.True(RowExists(name));
    }

    [Fact]
    public void Owner_EmptyName_ShowsRequiredError()
    {
        Open("/Owners/Create");
        Type("Phone", "+380501234567");
        Save();

        var error = WaitForText(By.CssSelector("[data-valmsg-for='FullName']"));
        Assert.Equal("Вкажіть ПІБ власника", error);
        Assert.EndsWith("/Owners/Create", Driver.Url);
    }

    [Fact]
    public void Owner_InvalidPhone_ShowsFormatErrorAndKeepsInput()
    {
        var name = Unique("Власник");
        Open("/Owners/Create");
        Type("FullName", name);
        Type("Phone", "0501234567");
        Save();

        var error = WaitForText(By.CssSelector("[data-valmsg-for='Phone']"));
        Assert.Equal("Телефон у форматі +380XXXXXXXXX", error);
        Assert.Equal(name, Driver.FindElement(By.Name("FullName")).GetAttribute("value"));
    }

    [Fact]
    public void Owner_Edit_ChangesAreShownInList()
    {
        var oldName = CreateOwner();
        var newName = Unique("Змінений");

        Open("/Owners");
        Row(oldName).FindElement(By.CssSelector("a.edit-link")).Click();
        Type("FullName", newName);
        Save();

        Assert.Equal("Зміни збережено", WaitFor(By.Id("success-message")).Text);
        Assert.True(RowExists(newName));
        Assert.False(RowExists(oldName));
    }

    [Fact]
    public void Visit_FullBookingFlow_AppearsScheduled()
    {
        var owner = CreateOwner();
        var pet = CreatePet(owner);
        var vet = CreateVet();

        BookVisit(pet, vet, Tomorrow(10));

        Assert.Equal("Візит заплановано, до сплати 500 грн", WaitFor(By.Id("success-message")).Text);
        var row = Row(pet);
        Assert.Contains(vet, row.Text);
        Assert.Equal("Заплановано", row.FindElement(By.CssSelector("td.status")).Text);
    }

    [Fact]
    public void Visit_OverlappingSlot_ShowsErrorAndKeepsInput()
    {
        var pet = CreatePet(CreateOwner());
        var vet = CreateVet();
        BookVisit(pet, vet, Tomorrow(10));
        WaitFor(By.Id("success-message"));

        BookVisit(pet, vet, Tomorrow(10, 15));

        Assert.Equal("Лікар уже має візит у цей час", WaitForText(By.Id("form-error")));
        var startValue = Driver.FindElement(By.Name("Start")).GetAttribute("value");
        Assert.Contains("T10:15", startValue);
        Open("/Visits");
        Assert.Single(Driver.FindElements(By.XPath($"//table[@id='items']//tr[td[normalize-space()='{pet}']]")));
    }

    [Fact]
    public void Visit_LateCancel_ShowsFeeMessageAndFee()
    {
        var pet = CreatePet(CreateOwner());
        var vet = CreateVet();

        var now = DateTime.Now;
        var start = now.TimeOfDay < TimeSpan.FromHours(9) ? DateTime.Today.AddHours(9) : DateTime.Today.AddDays(1).AddHours(9);
        BookVisit(pet, vet, start, price: "500");
        WaitFor(By.Id("success-message"));

        Row(pet).FindElement(By.CssSelector("button.cancel-button")).Click();

        Assert.Equal("Візит скасовано, штраф 250 грн", WaitFor(By.Id("success-message")).Text);
        var row = Row(pet);
        Assert.Equal("Скасовано", row.FindElement(By.CssSelector("td.status")).Text);
        Assert.Contains("250", row.FindElements(By.TagName("td"))[5].Text);
    }

    [Fact]
    public void Owner_WithPet_CannotBeDeleted()
    {
        var owner = CreateOwner();
        CreatePet(owner);

        Open("/Owners");
        Row(owner).FindElement(By.CssSelector("button.delete-button")).Click();

        Assert.Equal("Не можна видалити власника, у якого є тварини", WaitFor(By.Id("error-message")).Text);
        Assert.True(RowExists(owner));
    }
}
