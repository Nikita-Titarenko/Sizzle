using Sizzle.Application.Dtos;
using Sizzle.Application.Dtos.Base;
using Sizzle.Application.Dtos.Users;
using Sizzle.Domain.Common;

namespace Sizzle.Application.Services.Users;

public interface IUserService
{
    Task<Result<RegisterResultDto>> RegisterUserAsync(RegisterUserDto dto, CancellationToken cancellationToken = default);

    Task<Result> ResendRegistrationEmailAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<Result<ConfirmEmailResultDto>> ConfirmEmailAsync(ConfirmEmailDto dto, CancellationToken cancellationToken = default);

    Task<Result<LoginResultDto>> LoginAsync(LoginUserDto dto, CancellationToken cancellationToken = default);

    Task<Result<LoginResultDto>> LoginWithGoogleAsync(GoogleUserDto profile, CancellationToken cancellationToken = default);

    Task<Result<UserDto>> GetUserDtoAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<Result> UpdateUserProfileAsync(Guid userId, UpdateUserProfileDto dto, CancellationToken cancellationToken = default);

    Task<Result<PageResponse<UserListItemDto>>> GetUsersAsync(IEnumerable<string> roles, string? search, PaginationDto pagination,
        UsersSortBy sortBy, SortDirection sortDirection, CancellationToken cancellationToken = default);

    Task<Result> BanUserAsync(IEnumerable<string> roles, Guid targetUserId, int? days, string reason,
        CancellationToken cancellationToken = default);

    Task<Result> UnbanUserAsync(IEnumerable<string> roles, Guid targetUserId, CancellationToken cancellationToken = default);
}
