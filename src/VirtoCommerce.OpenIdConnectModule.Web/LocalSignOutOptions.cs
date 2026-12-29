using Microsoft.AspNetCore.Authentication;

namespace VirtoCommerce.OpenIdConnectModule.Web;

internal class LocalSignOutOptions : AuthenticationSchemeOptions
{
    public string SignedOutRedirectUri { get; set; }
}
