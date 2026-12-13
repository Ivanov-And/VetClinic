using System.ComponentModel.DataAnnotations;
using VetClinic.Web.Models;
using Xunit;

namespace VetClinic.Tests;

public class ModelValidationTests
{
    private static List<ValidationResult> Validate(object model)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(model, new ValidationContext(model), results, validateAllProperties: true);
        return results;
    }

    private static Owner ValidOwner() => new() { FullName = "Іван Петренко", Phone = "+380501234567" };

    private static Visit VisitWithPrice(decimal price) => new() { PetId = 1, VetId = 1, Price = price };

    [Fact]
    public void Owner_AllFieldsValid_HasNoErrors()
    {
        Assert.Empty(Validate(ValidOwner()));
    }

    [Theory]
    [InlineData("0501234567")]
    [InlineData("+38050123456")]
    [InlineData("+3805012345678")]
    [InlineData("телефон")]
    public void Owner_InvalidPhone_ReturnsFormatError(string phone)
    {
        var owner = ValidOwner();
        owner.Phone = phone;

        var error = Assert.Single(Validate(owner));

        Assert.Equal("Телефон у форматі +380XXXXXXXXX", error.ErrorMessage);
    }

    [Fact]
    public void Owner_EmptyName_ReturnsRequiredError()
    {
        var owner = ValidOwner();
        owner.FullName = "";

        var error = Assert.Single(Validate(owner));

        Assert.Equal("Вкажіть ПІБ власника", error.ErrorMessage);
    }

    [Fact]
    public void Owner_InvalidEmail_ReturnsError()
    {
        var owner = ValidOwner();
        owner.Email = "not-an-email";

        Assert.Single(Validate(owner));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(500)]
    [InlineData(100000)]
    public void Visit_PriceInRange_HasNoErrors(decimal price)
    {
        Assert.Empty(Validate(VisitWithPrice(price)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    [InlineData(100001)]
    public void Visit_PriceOutOfRange_ReturnsError(decimal price)
    {
        var error = Assert.Single(Validate(VisitWithPrice(price)));

        Assert.Equal("Ціна від 1 до 100000 грн", error.ErrorMessage);
    }
}
