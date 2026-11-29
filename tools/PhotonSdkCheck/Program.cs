using System;
using Photon.Realtime;
using RecNetPlugin;

// Offline SDK compatibility check. The marker is intentionally not a credential.
var fixture = new PhotonTicketCache.Credential("synthetic.marker.only", "123", 0);
var auth = new AuthenticationValues(fixture.Subject) { AuthType = CustomAuthenticationType.Custom };
fixture.AddCustomParameter(auth.AddAuthParameter);
if (auth.UserId != fixture.Subject || auth.AuthGetParameters != fixture.Parameter216 ||
    auth.AuthType != CustomAuthenticationType.Custom || auth.Token != null)
    throw new InvalidOperationException("Unexpected SDK custom authentication representation.");
Console.WriteLine("PASS | SDK custom-auth representation");
