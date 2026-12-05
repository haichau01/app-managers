using CarWash.Domain.Cashbook;

namespace CarWash.Application.Cashbook;

/// <summary>Ghi phiếu quỹ trong cùng transaction với hoá đơn (CLAUDE.md, "Ghi dữ liệu").</summary>
public interface IFundEntryRepository
{
    void Add(FundEntry entry);
}
