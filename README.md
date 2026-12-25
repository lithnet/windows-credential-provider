![](https://github.com/lithnet/miis-powershell/wiki/images/logo-ex-small.png)

# Windows Credential Provider
![](https://img.shields.io/nuget/vpre/lithnet.credentialprovider?label=Current%20prerelease)![](https://img.shields.io/nuget/v/Lithnet.CredentialProvider?label=Current%20release)
![](https://img.shields.io/nuget/dt/lithnet.credentialprovider)

A library for creating secure Windows Credential Providers in .NET, without the COM complications.

The Lithnet Credential Provider for Windows provides an easy way to create a credential provider, without having to implement the COM components. The COM components are still there, but abstracted away into a fully managed implementation.

## Getting started
* Create a new Class Library project. You can use .NET Framework 4.7.2 or later, or .NET 8.0, 9.0, or 10.0. You must build an x64 or x86 binary. You cannot use AnyCPU.
* Install the package from nuget `Install-Package Lithnet.CredentialProvider`

* Modify the `csproj` file and set `RegisterForComInterop` to `false`
```xml
<PropertyGroup>
    <TargetFramework>net472</TargetFramework>
    <RegisterForComInterop>false</RegisterForComInterop>
    <Platform>x64</Platform>
</PropertyGroup>
```

* If you are using .NET 8.0, 9.0, or 10.0, you must also set `EnableComHosting` to `true`.

```xml
<PropertyGroup>
    <TargetFramework>net8.0-windows</TargetFramework>
    <RegisterForComInterop>false</RegisterForComInterop>
    <Platform>x64</Platform>
    <EnableComHosting>true</EnableComHosting>
</PropertyGroup>
```

* Create a new class an inherit from `CredentialProviderBase`, as shown below, replacing the `ProgId` and `Guid` values with ones of your own

```cs
[ComVisible(true)]
[ClassInterface(ClassInterfaceType.None)]
[ProgId("MyCredentialProvider")]
[Guid("00000000-0000-0000-0000-000000000000")]
public class MyCredentialProvider : CredentialProviderBase
{
}
```

* Override the `IsUsageScenarioSupported` method, to specify which scenarios you want to support with your credential provider

```cs
public override bool IsUsageScenarioSupported(UsageScenario cpus, CredUIWinFlags dwFlags)
{
    switch (cpus)
    {
        case UsageScenario.Logon:
        case UsageScenario.UnlockWorkstation:
        case UsageScenario.CredUI:
        case UsageScenario.ChangePassword:
            return true;

        default:
            return false;
    }
}
```

* Override the  `GetControls` method, and provide the controls to render your UI. You can conditionally render based on the current scenario
```cs
public override IEnumerable<ControlBase> GetControls(UsageScenario cpus)
{
    yield return new CredentialProviderLabelControl("CredProviderLabel", "My first credential provider");
    
    var infoLabel = new SmallLabelControl("InfoLabel", "Enter your username and password please!");
    infoLabel.State = FieldState.DisplayInSelectedTile;
    yield return infoLabel;

    yield return new TextboxControl("UsernameField", "Username");
    var password = new SecurePasswordTextboxControl("PasswordField", "Password");
    yield return password;

    if (cpus == UsageScenario.ChangePassword)
    {
        var confirmPassword = new SecurePasswordTextboxControl("ConfirmPasswordField", "Confirm password");
        yield return confirmPassword;
        yield return new SubmitButtonControl("SubmitButton", "Submit", confirmPassword);
    }
    else
    {
        yield return new SubmitButtonControl("SubmitButton", "Submit", password);
    }
}
```

* Windows will ask for the tiles to show. You can determine if you want to show a generic tile (that is, a tile not associated with a user), or a user-specific tile. Windows will provide the list of known users for you to create tiles for.
```cs
public override bool ShouldIncludeUserTile(CredentialProviderUser user)
{
    return true;
}

public override bool ShouldIncludeGenericTile()
{
    return true;
}

public override CredentialTile CreateGenericTile()
{
    return new MyTile(this);
}

public override CredentialTile2 CreateUserTile(CredentialProviderUser user)
{
    return new MyTile(this, user);
}
```

Each `CredentialProviderUser` is a stable copy of the values that Windows supplied for that user enumeration. Its properties do not refresh after the object is created. A property is `null` if Windows did not supply that value. If Windows supplies a new user list, the library creates new user objects for that list. This behavior is the same for .NET Framework, normal .NET publishing, and NativeAOT publishing.

* Create your tile class. Inherit from `CredentialTile2` if you want to create personalized tiles supported by Windows 8 and later, or `CredentialTile` if you only want to implement a generic tile. Use `CredentialTile3` when an image must preserve transparency. Grab the instances of your controls in the `Initialize` method, so you can attach to their properties to read and respond to value changes. Finally, override the `GetCredentials` method, which is called when the user clicks the submit button.

```cs
public class MyTile : CredentialTile2
{
    private TextboxControl UsernameControl;
    private SecurePasswordTextboxControl PasswordControl;
    private SecurePasswordTextboxControl PasswordConfirmControl;

    public MyTile(CredentialProviderBase credentialProvider) : base(credentialProvider)
    {
    }

    public MyTile(CredentialProviderBase credentialProvider, CredentialProviderUser user) : base(credentialProvider, user)
    {
    }

    public string Username
    {
        get => UsernameControl.Text;
        set => UsernameControl.Text = value;
    }

    public SecureString Password
    {
        get => PasswordControl.Password;
        set => PasswordControl.Password = value;
    }

    public SecureString ConfirmPassword
    {
        get => PasswordConfirmControl.Password;
        set => PasswordConfirmControl.Password = value;
    }

    public override void Initialize()
    {
        if (UsageScenario == UsageScenario.ChangePassword)
        {
            this.PasswordConfirmControl = this.Controls.GetControl<SecurePasswordTextboxControl>("ConfirmPasswordField");
        }

        this.PasswordControl = this.Controls.GetControl<SecurePasswordTextboxControl>("PasswordField");
        this.UsernameControl = this.Controls.GetControl<TextboxControl>("UsernameField");

        Username = this.User?.QualifiedUserName;
    }

    protected override CredentialResponseBase GetCredentials()
    {
        string username;
        string domain;

        if (Username.Contains("\\"))
        {
            domain = Username.Split('\\')[0];
            username = Username.Split('\\')[1];
        }
        else
        {
            username = Username;
            domain = Environment.MachineName;
        }

        var spassword = Controls.GetControl<SecurePasswordTextboxControl>("PasswordField").Password;

        return new CredentialResponseSecure()
        {
            IsSuccess = true,
            Password = spassword,
            Domain = domain,
            Username = username
        };
    }
}
```

* Build your project and you have a functional credential provider!

## NativeAOT publishing

NativeAOT is optional. The same `Lithnet.CredentialProvider` package supports .NET Framework, normal .NET COM hosting, and NativeAOT publishing.

The `PublishAot` property is the switch between the normal .NET COM host and the NativeAOT entry path. During a NativeAOT publish, the package's source generator runs in the credential provider project and emits the native COM exports into that project's output. The exports call the NativeAOT adapters supplied by the package. When `PublishAot` is absent or false, the generator emits no exports and the existing COM host remains in use.

| Consumer build | Package behavior |
| --- | --- |
| .NET Framework | Uses the existing .NET Framework COM implementation. |
| Normal .NET build | Uses the existing .NET COM host implementation. |
| .NET publish with `PublishAot` set to `true` | Generates the native COM exports and includes the NativeAOT COM adapters. |

To publish a credential provider with NativeAOT, target .NET 8.0 or later and add `PublishAot` to the credential provider project. You don't need to add another package or write unmanaged exports.

```xml
<PropertyGroup>
    <TargetFramework>net10.0-windows</TargetFramework>
    <OutputType>Library</OutputType>
    <PublishAot>true</PublishAot>
</PropertyGroup>
```

Your `CredentialProviderBase` class must be public or internal and non-generic. Its containing types must also be accessible within the assembly. The class must have a `Guid` attribute and a public parameterless constructor. The build reports an error if it cannot generate the native COM entry points for the provider class.

Publish for each Windows architecture that you support. The published DLL contains the provider and the NativeAOT runtime for that architecture.

```powershell
dotnet publish -c Release -r win-x64
dotnet publish -c Release -r win-x86
dotnet publish -c Release -r win-arm64
```

.NET 8 NativeAOT supports `win-x64` and `win-arm64`. .NET 9 and later also support `win-x86`.

## Bitmap transparency

`CredentialProviderLogoControl` and `UserTileControl` both accept a `Bitmap`. The tile base class controls how Windows receives images that contain transparent or partially transparent pixels.

| Tile base class | Image behaviour |
|-----------------|-----------------|
| `CredentialTile` | Renders transparency against the control's `BackgroundColor`. |
| `CredentialTile2` | Renders transparency against the control's `BackgroundColor`. |
| `CredentialTile3` | Preserves the image's alpha channel and ignores `BackgroundColor`. |

Existing providers that inherit from `CredentialTile` or `CredentialTile2` keep their current behaviour. The default `BackgroundColor` is `#464646`.

To preserve transparency, inherit your tile class from `CredentialTile3` and provide a `Bitmap` with an alpha channel. The library selects the image representation required by Windows, so your provider does not need to handle that conversion.

```cs
public class MyTile : CredentialTile3
{
    public MyTile(CredentialProviderBase credentialProvider) : base(credentialProvider)
    {
    }

    public MyTile(CredentialProviderBase credentialProvider, CredentialProviderUser user) : base(credentialProvider, user)
    {
    }
}

public override IEnumerable<ControlBase> GetControls(UsageScenario cpus)
{
    Bitmap image = LoadTransparentBitmap();
    yield return new UserTileControl("UserTile", "User tile image", image);
    yield return new CredentialProviderLogoControl("ProviderLogo", "Credential provider logo", image);
}
```

## Installing the credential provider 
You can use the traditional methods of registering a credential provider (regasm, regsvr32, create registry keys etc), but we've provided a PowerShell module to automatically register your credential provider with a single command.

```powershell
Install-Module Lithnet.CredentialProvider.Management
Register-CredentialProvider -File C:\path-to-your-provider.dll
```

The management module reads managed assembly metadata, so its `-File` parameter does not currently accept a NativeAOT output DLL. For a NativeAOT provider, register the published DLL as the in-process COM server for the provider CLSID, set `ThreadingModel` to `Both`, and add the same CLSID under `HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Authentication\Credential Providers`. Use the registry view that matches the published architecture.

Run the following commands from an elevated PowerShell session. Use registry view `32` for a `win-x86` DLL. Use registry view `64` for a `win-x64` or `win-arm64` DLL.

```powershell
$providerId = '{00000000-0000-0000-0000-000000000000}'
$providerPath = (Resolve-Path 'C:\path-to-your-published-provider.dll').Path
$registryView = 64

reg.exe ADD "HKLM\SOFTWARE\Classes\CLSID\$providerId\InprocServer32" /ve /t REG_SZ /d $providerPath /f /reg:$registryView
reg.exe ADD "HKLM\SOFTWARE\Classes\CLSID\$providerId\InprocServer32" /v ThreadingModel /t REG_SZ /d Both /f /reg:$registryView
reg.exe ADD "HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Authentication\Credential Providers\$providerId" /f /reg:$registryView
```

You can disable, enable, and uninstall the provider with the following commands

```powershell
Disable-CredentialProvider -File "C:\path-to-your-provider.dll"
Enable-CredentialProvider -File "C:\path-to-your-provider.dll"
Unregister-CredentialProvider -File "C:\path-to-your-provider.dll"
```

Once the credential provider is registered, you can use the `Invoke-CredUI` cmdlet provided as part of the module, to bring up CredUI window and render your credential provider.

## How can I contribute to the project?
* Found an issue and want us to fix it? [Log it](https://github.com/lithnet/windows-credential-provider/issues)
* Want to fix an issue yourself or add functionality? Clone the project and submit a pull request

## Enteprise support
Enterprise support is not currently offered for this product.

## Keep up to date
* [Visit our blog](http://blog.lithnet.io)
* [Follow us on twitter](https://twitter.com/lithnet_io)![](http://twitter.com/favicon.ico)
