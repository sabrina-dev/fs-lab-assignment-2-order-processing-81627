using MediatR;
using OrderManagement.Application.Features.Products.Dtos;

namespace OrderManagement.Application.Features.Products.Queries.GetProducts;

public sealed record GetProductsQuery() : IRequest<IReadOnlyList<ProductDto>>;
