using System.Text.RegularExpressions;

namespace QrCode.Tests.Cards;

public class CardSecurityTests
{
    [Fact]
    public void Card_ids_are_12_base62_chars_and_distinct()
    {
        var ids = Enumerable.Range(0, 1000).Select(_ => CardId.New()).ToList();
        Assert.All(ids, id => Assert.Matches("^[0-9A-Za-z]{12}$", id));
        Assert.Equal(1000, ids.Distinct().Count());
    }

    [Fact]
    public void Manage_token_hash_matches_only_its_token()
    {
        var token = ManageToken.New();
        var hash = ManageToken.Hash(token);
        Assert.Equal(32, hash.Length);
        Assert.True(ManageToken.Matches(token, hash));
        Assert.False(ManageToken.Matches(ManageToken.New(), hash));
        Assert.False(ManageToken.Matches("", hash));
    }

    [Fact]
    public void Tokens_are_unique_and_url_safe()
    {
        var tokens = Enumerable.Range(0, 200).Select(_ => ManageToken.New()).ToList();
        Assert.Equal(200, tokens.Distinct().Count());
        Assert.All(tokens, t => Assert.DoesNotMatch(new Regex("[+/=]"), t));
    }

    [Fact]
    public void Kinds_are_the_five_templates()
    {
        Assert.Equal(["business", "birthday", "anniversary", "getwell", "congrats"], CardKinds.All);
        Assert.False(CardKinds.IsGreeting("business"));
        Assert.True(CardKinds.IsGreeting("birthday"));
        Assert.False(CardKinds.IsGreeting("nonsense"));
    }
}
