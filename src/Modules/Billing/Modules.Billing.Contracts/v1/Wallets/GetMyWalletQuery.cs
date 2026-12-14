using GhaylInsight.Modules.Billing.Contracts.Dtos;
using Mediator;

namespace GhaylInsight.Modules.Billing.Contracts.v1.Wallets;

public sealed record GetMyWalletQuery : IQuery<WalletDto>;
