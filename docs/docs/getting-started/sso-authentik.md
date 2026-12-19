---
sidebar_position: 4
---

# 🔐 SSO with Authentik

ImmichFrame supports OpenID Connect (OIDC) for single sign-on. This guide walks through setting up Authentik as the identity provider.

## What it does

When OIDC is configured, ImmichFrame can:

- Protect the **admin page (/admin)** — users must sign in before they can change any configuration.
- Optionally protect the **frame itself** — the slideshow won't start until the user authenticates (useful if the frame is accessible on the open internet).

:::warning HTTPS required
OIDC uses PKCE, which requires `crypto.subtle` — a browser API only available over **HTTPS**. ImmichFrame must be served over HTTPS for SSO to work. Accessing over plain HTTP will result in a redirect failure.
:::

## 1. Create a provider in Authentik

1. In the Authentik admin panel, go to **Applications → Providers → Create**.
2. Choose **OAuth2/OpenID Provider**.
3. Fill in the fields:

   | Field | Value |
   |---|---|
   | Name | `ImmichFrame` (or anything) |
   | Authorization flow | Your standard implicit or authorization code flow |
   | Client type | **Public** |
   | Client ID | Choose a value, e.g. `immichframe` — you'll need this later |
   | Redirect URIs | `https://your-immichframe-host/auth/callback` (**must match exactly**) |
   | Signing Key | Any available key |

4. Leave **Client Secret** blank — ImmichFrame uses PKCE (public client, no secret).
5. Save the provider.

## 2. Create an application in Authentik

1. Go to **Applications → Applications → Create**.
2. Set the **Provider** to the one you just created.
3. Save.

## 3. Bind users or groups to the application

By default Authentik won't let anyone log in until you bind at least one policy, group, or user to the application.

1. Open the application you just created and go to the **Policy / User / Group Bindings** tab.
2. Click **Bind existing policy / Create and bind policy**.
3. Switch to the **Group** tab and select the group whose members should be allowed to log in (e.g. your household group or `authentik Admins`).
4. Leave **Order** as `0` and **Failure Result** as **Don't Pass**, then save.

If you want to allow all authenticated Authentik users, bind the built-in `authentik Users` group.

## 4. Find your Authority URL

The authority URL is the OIDC issuer for your Authentik application. It follows this pattern:

```
https://your-authentik-host/application/o/<application-slug>/
```

The **application slug** is shown in Authentik under **Applications → Applications** — it's the lowercase identifier next to your application name.

ImmichFrame automatically discovers all OIDC endpoints by fetching:
```
https://your-authentik-host/application/o/<application-slug>/.well-known/openid-configuration
```

You can open that URL in a browser to verify it returns a JSON document before configuring ImmichFrame.

## 5. Configure ImmichFrame

Open ImmichFrame's **Settings** page and scroll to the **OIDC / SSO** section, or add these keys to your `Settings.yaml`:

```yaml
General:
  OidcAuthority: 'https://your-authentik-host/application/o/<application-slug>/'
  OidcClientId: 'immichframe'
  OidcScopes: 'openid profile'   # default, can be omitted
  OidcProtectFrame: false        # set to true to require login to view the slideshow
```

| Setting | Description |
|---|---|
| `OidcAuthority` | The issuer URL from Authentik. Must end with a `/`. |
| `OidcClientId` | The Client ID you chose in step 1. |
| `OidcScopes` | Scopes to request. `openid profile` is sufficient for authentication. |
| `OidcProtectFrame` | When `true`, the slideshow itself requires login. When `false`, only the admin page (/admin) is protected. |

## 6. Verify

Navigate to your ImmichFrame URL. If everything is configured correctly:

- Opening **Settings** will redirect you to Authentik's login page.
- After signing in you'll be sent back to `/auth/callback` and then on to Settings.
- If `OidcProtectFrame` is enabled, the slideshow page will also redirect to Authentik before showing any photos.

## Troubleshooting

**Redirect URI mismatch** — This is the most common setup error. Authentik will reject the login if the redirect URI doesn't exactly match what ImmichFrame sends: `https://your-immichframe-host/auth/callback`. Check for trailing slashes, `http` vs `https`, and port numbers.

**Blank page after callback** — The authority URL is wrong or unreachable from the browser. Open the `.well-known/openid-configuration` URL directly to confirm it returns JSON.

**Admin page loops back to login** — The access token may have expired or the scopes don't include `openid`. Make sure `OidcScopes` contains at least `openid profile`.
