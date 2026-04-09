using JanIvanProject.Api.Models.Dto;

namespace JanIvanProject.Api.Services;

public interface IDrawService
{
    Task<DrawResponse> ExecuteDrawAsync();
    Task<HistoryResponse> GetHistoryAsync();
}
