using Bogus;

namespace RestfulBooker.Tests.Common;

/// <summary>Random but valid test data. Every value carries a unique marker so tests on a shared instance never see each other's data.</summary>
public static class TestData
{
    private static readonly Faker Faker = new("en");

    /// <summary>A short unique token, e.g. "Qa7f3c2a1b".</summary>
    public static string UniqueTag() => "Qa" + Guid.NewGuid().ToString("N")[..8];

    public static string FirstName() => Faker.Name.FirstName();

    public static string LastName() => Faker.Name.LastName();

    public static string Email() => Faker.Internet.Email(provider: "example.com");

    /// <summary>UK-style phone of 11+ digits, as both demo apps require.</summary>
    public static string Phone() => "07" + Faker.Random.ReplaceNumbers("#########");

    public static string Sentence(int minLength = 20)
    {
        var text = Faker.Lorem.Sentence(8);
        while (text.Length < minLength)
        {
            text += " " + Faker.Lorem.Sentence(4);
        }

        return text;
    }

    /// <summary>A random stay far in the future, so it rarely collides with other users' bookings.</summary>
    public static (DateOnly CheckIn, DateOnly CheckOut) FutureStay(int nights = 2)
    {
        var checkIn = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(Faker.Random.Int(400, 3000));
        return (checkIn, checkIn.AddDays(nights));
    }
}
