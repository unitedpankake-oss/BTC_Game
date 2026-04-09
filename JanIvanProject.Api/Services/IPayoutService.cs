namespace JanIvanProject.Api.Services;

public interface IPayoutService
{
    Task ProcessPayoutsAsync(int drawResultId);
}
