using System.ComponentModel.DataAnnotations;
using IntelliumTaskApi.DTOs.Subtasks;
using IntelliumTaskApi.DTOs.Tasks;
using IntelliumTaskApi.DTOs.Validation;

namespace IntelliumTaskApi.Tests;

public class NotWhitespaceAttributeTests
{
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t")]
    [InlineData("\n")]
    public void IsValid_ShouldRejectEmptyOrWhitespaceTitles(string title)
    {
        // Arrange
        var attribute = new NotWhitespaceAttribute();

        // Act
        var result = attribute.IsValid(title);

        // Assert
        Assert.False(result);
    }

    [Theory]
    [InlineData("Görev başlığı")]
    [InlineData("  Görev başlığı  ")]
    public void IsValid_ShouldAcceptNonWhitespaceTitles(string title)
    {
        // Arrange
        var attribute = new NotWhitespaceAttribute();

        // Act
        var result = attribute.IsValid(title);

        // Assert
        Assert.True(result);
    }

    [Fact]
    public void CreateTaskDto_ShouldRejectWhitespaceTitle()
    {
        AssertTitleIsInvalid(new CreateTaskDto { Title = "   " });
    }

    [Fact]
    public void UpdateTaskDto_ShouldRejectWhitespaceTitle()
    {
        AssertTitleIsInvalid(new UpdateTaskDto { Title = "   " });
    }

    [Fact]
    public void CreateSubtaskDto_ShouldRejectWhitespaceTitle()
    {
        AssertTitleIsInvalid(new CreateSubtaskDto { Title = "   " });
    }

    private static void AssertTitleIsInvalid(object dto)
    {
        var validationResults = new List<ValidationResult>();
        var context = new ValidationContext(dto);

        var isValid = Validator.TryValidateObject(
            dto,
            context,
            validationResults,
            validateAllProperties: true);

        Assert.False(isValid);
        Assert.NotEmpty(validationResults);
    }
}