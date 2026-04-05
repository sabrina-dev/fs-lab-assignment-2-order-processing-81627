using AutoMapper;
using MediatR;
using Microsoft.EntityFrameworkCore;
using OrderManagement.Application.Abstractions.Persistence;
using OrderManagement.Application.Features.Products.Dtos;

namespace OrderManagement.Application.Features.Products.Queries.GetProducts;

public sealed class GetProductsQueryHandler(IApplicationDbContext dbContext, IMapper mapper)
    : IRequestHandler<GetProductsQuery, IReadOnlyList<ProductDto>>
{
    public async Task<IReadOnlyList<ProductDto>> Handle(GetProductsQuery request, CancellationToken cancellationToken)
    {
        var products = await dbContext.Products
            .AsNoTracking()
            .Where(product => product.IsActive)
            .OrderBy(product => product.Name)
            .ToListAsync(cancellationToken);

        return mapper.Map<List<ProductDto>>(products);
    }
}
