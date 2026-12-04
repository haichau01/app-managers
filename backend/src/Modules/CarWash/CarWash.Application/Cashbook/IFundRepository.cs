using CarWash.Domain.Cashbook;

namespace CarWash.Application.Cashbook;

public interface IFundRepository
{
    void Add(Fund fund);
}
