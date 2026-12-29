using System.Text.Encodings.Web;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace VirtoCommerce.OpenIdConnectModule.Web;

internal class LocalSignOutHandler(IOptionsMonitor<LocalSignOutOptions> options, ILoggerFactory logger, UrlEncoder encoder)
    : SignOutAuthenticationHandler<LocalSignOutOptions>(options, logger, encoder)
{
    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        return Task.FromResult(AuthenticateResult.NoResult());
    }

    protected override Task HandleSignOutAsync(AuthenticationProperties properties)
    {
        // The platform has already removed its own cookies (SignInManager.SignOutAsync)
        Response.Redirect(string.IsNullOrEmpty(properties.RedirectUri) ? GetDefaultRedirectUri() : properties.RedirectUri);

        return Task.CompletedTask;
    }

    private string GetDefaultRedirectUri()
    {
        return Options.SignedOutRedirectUri.StartsWith('/')
            ? BuildRedirectUri(Options.SignedOutRedirectUri)
            : Options.SignedOutRedirectUri;
    }
}
