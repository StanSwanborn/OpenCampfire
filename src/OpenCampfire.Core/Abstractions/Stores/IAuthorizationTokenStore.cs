using OpenCampfire.Core.Models;

namespace OpenCampfire.Core.Abstractions.Stores;

internal interface IAuthorizationTokenStore
{
    AuthorizationToken? Load();

    void Save(AuthorizationToken token);

    void Clear();
}