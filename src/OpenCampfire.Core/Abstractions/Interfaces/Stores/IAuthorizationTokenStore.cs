using OpenCampfire.Core.Abstractions.Entities;

namespace OpenCampfire.Core.Abstractions.Interfaces;

public interface IAuthorizationTokenStore
{
    AuthorizationToken? Load();

    void Save(AuthorizationToken token);

    void Clear();
}