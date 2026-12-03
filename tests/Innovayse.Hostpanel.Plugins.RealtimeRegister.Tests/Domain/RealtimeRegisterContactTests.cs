using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.RealtimeRegister.Domain;
using Innovayse.Hostpanel.Plugins.RealtimeRegister.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Tests.Domain;

/// <summary>
/// The contact in the vendor shape: the checks, the phone format and the handle derived from the fields.
/// </summary>
public sealed class RealtimeRegisterContactTests
{
    /// <summary>
    /// The same fields give the same handle; another field gives another one; the handle is a valid one.
    /// </summary>
    [Fact]
    public void Handle_SameAndOtherFields_IsStableAndValid()
    {
        var first = RealtimeRegisterContact.TryFrom(FakeContacts.Host());
        var again = RealtimeRegisterContact.TryFrom(FakeContacts.Host());
        var other = RealtimeRegisterContact.TryFrom(FakeContacts.Host(email: "other@example.test"));

        Assert.Equal(first?.Handle, again?.Handle);
        Assert.NotEqual(first?.Handle, other?.Handle);
        Assert.True(RealtimeRegisterConnection.IsHandle(first?.Handle ?? string.Empty));
    }

    /// <summary>The two address lines are kept and the name is joined; a blank state is left out.</summary>
    [Fact]
    public void TryFrom_CompleteContact_JoinsTheNameAndKeepsTheLines()
    {
        var contact = RealtimeRegisterContact.TryFrom(FakeContacts.Host() with { State = " " });

        Assert.Equal("Jane Doe", contact?.Name);
        Assert.Equal(new[] { "1 Example Street", "Suite 2" }, contact?.AddressLines);
        Assert.Null(contact?.State);
    }

    /// <summary>A contact that misses a required field or has a country that is not two letters is refused.</summary>
    [Fact]
    public void TryFrom_IncompleteContact_IsRefused()
    {
        Assert.Null(RealtimeRegisterContact.TryFrom(FakeContacts.Host() with { City = " " }));
        Assert.Null(RealtimeRegisterContact.TryFrom(FakeContacts.Host() with { Country = "USA" }));
        Assert.Null(RealtimeRegisterContact.TryFrom(FakeContacts.Host() with { PostalCode = new string('1', 17) }));
        Assert.Null(RealtimeRegisterContact.TryFrom(FakeContacts.Host() with { Email = "a@b" }));
    }

    /// <summary>
    /// A phone is accepted only with the dot after the country calling code, and separators are dropped.
    /// </summary>
    /// <param name="text">The phone as the host stores it.</param>
    /// <param name="expected">The phone the API takes, or null.</param>
    [Theory]
    [InlineData("+31.384530759", "+31.384530759")]
    [InlineData(" +1.555 0100 ", "+1.5550100")]
    [InlineData("+44.(20) 7946-0000", "+44.2079460000")]
    [InlineData("+15550100", null)]
    [InlineData("31.384530759", null)]
    [InlineData("+1234.5550100", null)]
    [InlineData("+1.555x0100", null)]
    [InlineData("+1.123456789012345", null)]
    public void Normalize_Phones_AcceptOnlyTheVendorFormat(string text, string? expected)
    {
        Assert.Equal(expected, RealtimeRegisterPhone.Normalize(text));
    }

    /// <summary>
    /// A phone the host sent in parts is formatted from them, so a number without the dot in its text is accepted, and
    /// the parts win over the text.
    /// </summary>
    [Fact]
    public void TryFrom_StructuredPhone_IsFormattedFromItsParts()
    {
        var contact = FakeContacts.Host() with
        {
            Phone = "+374 10 123456",
            PhoneNumber = RegistrarPhone.Create(374, "10123456"),
        };

        Assert.Equal("+374.10123456", RealtimeRegisterContact.TryFrom(contact)?.Voice);
    }

    /// <summary>
    /// Without parts the text is read as before: with the dot it is accepted, without it the contact is refused.
    /// </summary>
    [Fact]
    public void TryFrom_NoStructuredPhone_FallsBackToTheText()
    {
        Assert.Equal("+1.5550100", RealtimeRegisterContact.TryFrom(FakeContacts.Host())?.Voice);
        Assert.Null(RealtimeRegisterContact.TryFrom(FakeContacts.Host() with { Phone = "+15550100" }));
    }

    /// <summary>
    /// Every number in parts fits the API: the longest E.164 number, 15 digits, is exactly the 17 characters it
    /// accepts.
    /// </summary>
    [Fact]
    public void FromParts_LongestE164Number_FitsTheApi()
    {
        Assert.Equal("+1.5550100", RealtimeRegisterPhone.FromParts(RegistrarPhone.Create(1, "5550100")));
        Assert.Equal("+374.123456789012", RealtimeRegisterPhone.FromParts(RegistrarPhone.Create(374, "123456789012")));
    }

    /// <summary>A contact read back splits its one name at the first space.</summary>
    [Fact]
    public void ToRegistrar_NameOfThreeWords_SplitsAtTheFirstSpace()
    {
        var contact = new RealtimeRegisterContact(
            "Ana Maria Lopez",
            null,
            ["1 Example Street"],
            "12345",
            "Example City",
            null,
            "ES",
            "ana@example.test",
            "+34.900000000");

        var host = contact.ToRegistrar();

        Assert.Equal("Ana", host.FirstName);
        Assert.Equal("Maria Lopez", host.LastName);
        Assert.Null(host.Address2);
    }
}
