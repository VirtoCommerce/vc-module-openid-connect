using System;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VirtoCommerce.OpenIdConnectModule.Core.Models;
using VirtoCommerce.OpenIdConnectModule.Data.Services;
using VirtoCommerce.Platform.Core.Modularity;
using VirtoCommerce.Platform.Core.Security.ExternalSignIn;
using VirtoCommerce.Platform.Security.ExternalSignIn;

namespace VirtoCommerce.OpenIdConnectModule.Web;

public class Module : IModule, IHasConfiguration
{
    public ManifestModuleInfo ModuleInfo { get; set; }
    public IConfiguration Configuration { get; set; }

    public void Initialize(IServiceCollection serviceCollection)
    {
        var oidcSection = Configuration.GetSection("oidc");
        if (!oidcSection.GetChildren().Any())
        {
            return;
        }

        // Support both single and multiple configurations
        // Single:   "oidc": {...}
        // Multiple: "oidc": [{...}, {...}]
        if (oidcSection.GetSection("0").Exists())
        {
            foreach (var section in oidcSection.GetChildren())
            {
                RegisterOidcProvider(serviceCollection, section);
            }
        }
        else
        {
            RegisterOidcProvider(serviceCollection, oidcSection);
        }
    }

    private static void RegisterOidcProvider(IServiceCollection serviceCollection, IConfigurationSection oidcSection)
    {
        var options = new OidcOptions();
        oidcSection.Bind(options);

        if (options.Enabled)
        {
            var authBuilder = new AuthenticationBuilder(serviceCollection);
            var localSignOutScheme = $"{options.AuthenticationType}.LocalSignOut";

            authBuilder.AddOpenIdConnect(options.AuthenticationType, options.AuthenticationCaption,
                openIdConnectOptions =>
                {
                    openIdConnectOptions.MapInboundClaims = false;

                    openIdConnectOptions.Scope.Clear();
                    if (!oidcSection.GetSection("Scope").Exists())
                    {
                        openIdConnectOptions.Scope.Add("openid");
                        openIdConnectOptions.Scope.Add("profile");
                        openIdConnectOptions.Scope.Add("email");
                    }

                    oidcSection.Bind(openIdConnectOptions);

                    openIdConnectOptions.Events.OnRedirectToIdentityProvider = context =>
                    {
                        var oidcUrl = context.Properties.GetOidcUrl();
                        if (!string.IsNullOrEmpty(oidcUrl))
                        {
                            context.ProtocolMessage.RedirectUri = oidcUrl;
                        }

                        return Task.CompletedTask;
                    };

                    openIdConnectOptions.Events.OnRedirectToIdentityProviderForSignOut = context =>
                        OnRedirectToIdentityProviderForSignOut(context, options.EndSessionEndpoint);

                    if (!options.SignOutFromProvider)
                    {
                        // OpenIdConnectHandler requests the provider's metadata before it raises the sign-out event,
                        // so sign-out would fail when the provider is unavailable.
                        openIdConnectOptions.ForwardSignOut ??= localSignOutScheme;
                    }

                    openIdConnectOptions.Events.OnAccessDenied = context =>
                    {
                        // Need a base URI (any) to work with relative URLs
                        var baseUri = new Uri("https://localhost");
                        var uri = new Uri(baseUri, context.ReturnUrl);
                        var returnUrl = HttpUtility.ParseQueryString(uri.Query).GetValues(context.ReturnUrlParameter)?.FirstOrDefault();

                        context.Response.Redirect(returnUrl ?? "/");
                        context.HandleResponse();

                        return Task.CompletedTask;
                    };
                });

            authBuilder.AddScheme<LocalSignOutOptions, LocalSignOutHandler>(localSignOutScheme,
                localSignOutOptions => localSignOutOptions.SignedOutRedirectUri = oidcSection.GetValue(nameof(OpenIdConnectOptions.SignedOutRedirectUri), "/"));

            serviceCollection.AddSingleton(new ExternalSignInProviderConfiguration
            {
                AuthenticationType = options.AuthenticationType,
                Provider = new OidcExternalSignInProvider(options),
                LogoUrl = options.LogoUrl,
            });
        }
    }

    private static Task OnRedirectToIdentityProviderForSignOut(RedirectContext context, string endSessionEndpoint)
    {
        if (string.IsNullOrEmpty(context.ProtocolMessage.IssuerAddress) && !string.IsNullOrEmpty(endSessionEndpoint))
        {
            context.ProtocolMessage.IssuerAddress = endSessionEndpoint;
        }

        return Task.CompletedTask;
    }

    public void PostInitialize(IApplicationBuilder appBuilder)
    {
        // Nothing to do here
    }

    public void Uninstall()
    {
        // Nothing to do here
    }
}
