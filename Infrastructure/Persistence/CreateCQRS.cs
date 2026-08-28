using Domain.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using System.Text;

namespace Infrastructure.Persistence
{
    public static class CreateCQRS
    {
        #region Helper Methods
        public static string Pluralize(this string text)
        {
            if (text.EndsWith("y"))
            {
                text = $"{text.Substring(0, text.Length - 1)}ies";
            }
            else
            {
                text = $"{text}s";
            }
            return text;
        }

        private static string TypeMap(string type) => type switch
        {
            "Int32" => "int",
            "Int64" => "long",
            "String" => "string",
            "Boolean" => "bool",
            "DateTime" => "DateTime",
            "Decimal" => "decimal",
            "Double" => "double",
            "Single" => "float",
            "Byte[]" => "byte[]",
            _ => type
        };

        private static string GetNullableType(IProperty property)
        {
            var baseType = TypeMap(property.ClrType.Name);
            return property.IsNullable && baseType != "string" ? $"{baseType}?" : baseType;
        }

        private static string GetOptionalNullableType(IProperty property)
        {
            var baseType = TypeMap(property.ClrType.Name);
            if (baseType == "Nullable`1")
            {
                var underlyingType = Nullable.GetUnderlyingType(property.ClrType);
                if (underlyingType != null)
                {
                    baseType = TypeMap(underlyingType.Name);
                }
            }
            return baseType.EndsWith("?") ? baseType : $"{baseType}?";
        }

        private static bool IsAuditableEntity(string propName)
        {
            Type baseEntity = typeof(BaseAuditableEntity);
            var properties = baseEntity.GetProperties();
            return properties.Any(p => p.Name == propName);
        }

        private static bool IsBaseEntity(string propName)
        {
            Type baseEntity = typeof(BaseEntity);
            var properties = baseEntity.GetProperties();
            return properties.Any(p => p.Name == propName);
        }
        #endregion

        #region Main Generation Method
        public static void GenerateAllCQRS(Type entity, IEnumerable<IProperty> properties, string baseFolderPath)
        {
            var entityFolder = Path.Combine(baseFolderPath, entity.Name.Pluralize());
            Directory.CreateDirectory(entityFolder);

            // Generate Commands
            GenerateCreateCommand(entity, properties, entityFolder);
            GenerateUpdateCommand(entity, properties, entityFolder);
            GenerateDeleteCommand(entity, properties, entityFolder);

            // Generate Queries
            GenerateEntityDto(entity, properties, entityFolder);
            GenerateGetAllQuery(entity, properties, entityFolder);
            GenerateGetByIdQuery(entity, properties, entityFolder);
            GenerateGetPagedQuery(entity, properties, entityFolder);
        }
        #endregion

        #region Command Generation
        private static void GenerateCreateCommand(Type entity, IEnumerable<IProperty> properties, string entityFolder)
        {
            var commandsFolder = Path.Combine(entityFolder, "Commands", "Create");
            Directory.CreateDirectory(commandsFolder);

            var className = $"Create{entity.Name}Command";
            var builder = new StringBuilder();

            // Command class
            builder.AppendLine("using Application.Common.Interfaces;");
            builder.AppendLine("using Application.Common.Models;");
            builder.AppendLine("using Domain.Entities;");
            builder.AppendLine();
            builder.AppendLine($"namespace Application.{entity.Name.Pluralize()}.Commands;");
            builder.AppendLine();
            builder.AppendLine($"public record {className} : IRequest<ResponseDto>");
            builder.AppendLine("{");

            foreach (var property in properties)
            {
                if (IsAuditableEntity(property.Name) || IsBaseEntity(property.Name))
                    continue;

                var propertyType = GetNullableType(property);
                builder.AppendLine($"\tpublic {propertyType} {property.Name} {{ get; init; }}");
            }

            builder.AppendLine("}");
            builder.AppendLine();

            // Handler class
            builder.AppendLine($"internal class {className}Handler : IRequestHandler<{className}, ResponseDto>");
            builder.AppendLine("{");
            builder.AppendLine("\tprivate readonly IApplicationDbContext _context;");
            builder.AppendLine();
            builder.AppendLine($"\tpublic {className}Handler(IApplicationDbContext context)");
            builder.AppendLine("\t{");
            builder.AppendLine("\t\t_context = context;");
            builder.AppendLine("\t}");
            builder.AppendLine();
            builder.AppendLine($"\tpublic async Task<ResponseDto> Handle({className} request, CancellationToken cancellationToken)");
            builder.AppendLine("\t{");
            builder.AppendLine($"\t\tvar {entity.Name.ToLower()} = new {entity.Name}");
            builder.AppendLine("\t\t{");

            foreach (var property in properties)
            {
                if (IsAuditableEntity(property.Name) || IsBaseEntity(property.Name))
                    continue;
                builder.AppendLine($"\t\t\t{property.Name} = request.{property.Name},");
            }

            builder.AppendLine("\t\t};");
            builder.AppendLine();
            builder.AppendLine($"\t\t_context.{entity.Name.Pluralize()}.Add({entity.Name.ToLower()});");
            builder.AppendLine("\t\tawait _context.SaveChangesAsync(cancellationToken);");
            builder.AppendLine();
            builder.AppendLine("\t\treturn new ResponseDto");
            builder.AppendLine("\t\t{");
            builder.AppendLine("\t\t\tDisplayMessage = \"Record has been added successfully\"");
            builder.AppendLine("\t\t};");
            builder.AppendLine("\t}");
            builder.AppendLine("}");

            var fileName = $"{className}.cs";
            var filePath = Path.Combine(commandsFolder, fileName);
            File.WriteAllText(filePath, builder.ToString());

            // Generate validator
            GenerateCreateValidator(className, entity, properties, commandsFolder);
        }

        private static void GenerateCreateValidator(string className, Type entity, IEnumerable<IProperty> properties, string folderPath)
        {
            var builder = new StringBuilder();
            builder.AppendLine("using FluentValidation;");
            builder.AppendLine();
            builder.AppendLine($"namespace Application.{entity.Name.Pluralize()}.Commands;");
            builder.AppendLine();
            builder.AppendLine($"public class {className}Validator : AbstractValidator<{className}>");
            builder.AppendLine("{");
            builder.AppendLine($"\tpublic {className}Validator()");
            builder.AppendLine("\t{");

            foreach (var property in properties)
            {
                if (IsAuditableEntity(property.Name) || IsBaseEntity(property.Name))
                    continue;

                if (TypeMap(property.ClrType.Name) == "string" && !property.IsNullable)
                {
                    var maxLength = property.GetMaxLength();
                    builder.Append($"\t\tRuleFor(m => m.{property.Name}).NotEmpty()");
                    if (maxLength.HasValue)
                    {
                        builder.Append($".MaximumLength({maxLength.Value})");
                    }
                    builder.AppendLine(";");
                }
            }

            builder.AppendLine("\t}");
            builder.AppendLine("}");

            var fileName = $"{className}Validator.cs";
            var filePath = Path.Combine(folderPath, fileName);
            File.WriteAllText(filePath, builder.ToString());
        }

        private static void GenerateUpdateCommand(Type entity, IEnumerable<IProperty> properties, string entityFolder)
        {
            var commandsFolder = Path.Combine(entityFolder, "Commands", "Update");
            Directory.CreateDirectory(commandsFolder);

            var className = $"Update{entity.Name}Command";
            var builder = new StringBuilder();

            // Command class
            builder.AppendLine("using Application.Common.Interfaces;");
            builder.AppendLine("using Application.Common.Models;");
            builder.AppendLine();
            builder.AppendLine($"namespace Application.{entity.Name.Pluralize()}.Commands;");
            builder.AppendLine();
            builder.AppendLine($"public record {className} : IRequest<ResponseDto>");
            builder.AppendLine("{");
            builder.AppendLine("\tpublic string Id { get; init; } = null!;");

            foreach (var property in properties)
            {
                if (IsAuditableEntity(property.Name) || IsBaseEntity(property.Name))
                    continue;

                var propertyType = GetNullableType(property);
                builder.AppendLine($"\tpublic {propertyType} {property.Name} {{ get; init; }}");
            }

            builder.AppendLine("}");
            builder.AppendLine();

            // Handler class
            builder.AppendLine($"internal class {className}Handler : IRequestHandler<{className}, ResponseDto>");
            builder.AppendLine("{");
            builder.AppendLine("\tprivate readonly IApplicationDbContext _context;");
            builder.AppendLine("\tprivate readonly IEncryptionService _encryptionService;");
            builder.AppendLine();
            builder.AppendLine($"\tpublic {className}Handler(IApplicationDbContext context, IEncryptionService encryptionService)");
            builder.AppendLine("\t{");
            builder.AppendLine("\t\t_context = context;");
            builder.AppendLine("\t\t_encryptionService = encryptionService;");
            builder.AppendLine("\t}");
            builder.AppendLine();
            builder.AppendLine($"\tpublic async Task<ResponseDto> Handle({className} request, CancellationToken cancellationToken)");
            builder.AppendLine("\t{");
            builder.AppendLine("\t\tvar id = _encryptionService.GetDecryptedId(request.Id);");
            builder.AppendLine($"\t\tvar entity = await _context.{entity.Name.Pluralize()}.FirstAsync(m => m.Id == id, cancellationToken);");
            builder.AppendLine();

            foreach (var property in properties)
            {
                if (IsAuditableEntity(property.Name) || IsBaseEntity(property.Name))
                    continue;
                builder.AppendLine($"\t\tentity.{property.Name} = request.{property.Name};");
            }

            builder.AppendLine();
            builder.AppendLine("\t\tawait _context.SaveChangesAsync(cancellationToken);");
            builder.AppendLine();
            builder.AppendLine("\t\treturn new ResponseDto");
            builder.AppendLine("\t\t{");
            builder.AppendLine("\t\t\tDisplayMessage = \"Record has been updated successfully\"");
            builder.AppendLine("\t\t};");
            builder.AppendLine("\t}");
            builder.AppendLine("}");

            var fileName = $"{className}.cs";
            var filePath = Path.Combine(commandsFolder, fileName);
            File.WriteAllText(filePath, builder.ToString());

            // Generate validator
            GenerateUpdateValidator(className, entity, properties, commandsFolder);
        }

        private static void GenerateUpdateValidator(string className, Type entity, IEnumerable<IProperty> properties, string folderPath)
        {
            var builder = new StringBuilder();
            builder.AppendLine("using Application.Common.Interfaces;");
            builder.AppendLine("using FluentValidation;");
            builder.AppendLine();
            builder.AppendLine($"namespace Application.{entity.Name.Pluralize()}.Commands;");
            builder.AppendLine();
            builder.AppendLine($"public class {className}Validator : AbstractValidator<{className}>");
            builder.AppendLine("{");
            builder.AppendLine($"\tpublic {className}Validator(IEncryptionService encryptionService)");
            builder.AppendLine("\t{");
            builder.AppendLine("\t\tRuleFor(m => m.Id).NotEmpty().Must(encryptionService.IsValidId);");

            foreach (var property in properties)
            {
                if (IsAuditableEntity(property.Name) || IsBaseEntity(property.Name))
                    continue;

                if (TypeMap(property.ClrType.Name) == "string" && !property.IsNullable)
                {
                    var maxLength = property.GetMaxLength();
                    builder.Append($"\t\tRuleFor(m => m.{property.Name}).NotEmpty()");
                    if (maxLength.HasValue)
                    {
                        builder.Append($".MaximumLength({maxLength.Value})");
                    }
                    builder.AppendLine(";");
                }
            }

            builder.AppendLine("\t}");
            builder.AppendLine("}");

            var fileName = $"{className}Validator.cs";
            var filePath = Path.Combine(folderPath, fileName);
            File.WriteAllText(filePath, builder.ToString());
        }

        private static void GenerateDeleteCommand(Type entity, IEnumerable<IProperty> properties, string entityFolder)
        {
            var commandsFolder = Path.Combine(entityFolder, "Commands", "Delete");
            Directory.CreateDirectory(commandsFolder);

            var className = $"Delete{entity.Name}Command";
            var builder = new StringBuilder();

            // Command class
            builder.AppendLine("using Application.Common.Interfaces;");
            builder.AppendLine("using Application.Common.Models;");
            builder.AppendLine();
            builder.AppendLine($"namespace Application.{entity.Name.Pluralize()}.Commands;");
            builder.AppendLine();
            builder.AppendLine($"public record {className} : IRequest<ResponseDto>");
            builder.AppendLine("{");
            builder.AppendLine("\tpublic string Id { get; set; } = null!;");
            builder.AppendLine("}");
            builder.AppendLine();

            // Handler class
            builder.AppendLine($"internal class {className}Handler : IRequestHandler<{className}, ResponseDto>");
            builder.AppendLine("{");
            builder.AppendLine("\tprivate readonly IApplicationDbContext _context;");
            builder.AppendLine("\tprivate readonly IEncryptionService _encryptionService;");
            builder.AppendLine();
            builder.AppendLine($"\tpublic {className}Handler(IApplicationDbContext context, IEncryptionService encryptionService)");
            builder.AppendLine("\t{");
            builder.AppendLine("\t\t_context = context;");
            builder.AppendLine("\t\t_encryptionService = encryptionService;");
            builder.AppendLine("\t}");
            builder.AppendLine();
            builder.AppendLine($"\tpublic async Task<ResponseDto> Handle({className} request, CancellationToken cancellationToken)");
            builder.AppendLine("\t{");
            builder.AppendLine("\t\tvar id = _encryptionService.GetDecryptedId(request.Id);");
            builder.AppendLine($"\t\tvar entity = await _context.{entity.Name.Pluralize()}.FirstAsync(m => m.Id == id, cancellationToken);");
            builder.AppendLine($"\t\t_context.{entity.Name.Pluralize()}.Remove(entity);");
            builder.AppendLine("\t\tawait _context.SaveChangesAsync(cancellationToken);");
            builder.AppendLine();
            builder.AppendLine("\t\treturn new ResponseDto");
            builder.AppendLine("\t\t{");
            builder.AppendLine("\t\t\tDisplayMessage = \"Record has been deleted successfully\"");
            builder.AppendLine("\t\t};");
            builder.AppendLine("\t}");
            builder.AppendLine("}");

            var fileName = $"{className}.cs";
            var filePath = Path.Combine(commandsFolder, fileName);
            File.WriteAllText(filePath, builder.ToString());

            // Generate validator
            GenerateDeleteValidator(className, entity, commandsFolder);
        }

        private static void GenerateDeleteValidator(string className, Type entity, string folderPath)
        {
            var builder = new StringBuilder();
            builder.AppendLine("using Application.Common.Interfaces;");
            builder.AppendLine("using FluentValidation;");
            builder.AppendLine();
            builder.AppendLine($"namespace Application.{entity.Name.Pluralize()}.Commands;");
            builder.AppendLine();
            builder.AppendLine($"public class {className}Validator : AbstractValidator<{className}>");
            builder.AppendLine("{");
            builder.AppendLine($"\tpublic {className}Validator(IEncryptionService encryptionService)");
            builder.AppendLine("\t{");
            builder.AppendLine("\t\tRuleFor(m => m.Id).NotEmpty().Must(encryptionService.IsValidId);");
            builder.AppendLine("\t}");
            builder.AppendLine("}");

            var fileName = $"{className}Validator.cs";
            var filePath = Path.Combine(folderPath, fileName);
            File.WriteAllText(filePath, builder.ToString());
        }
        #endregion

        #region Query Generation
        private static void GenerateEntityDto(Type entity, IEnumerable<IProperty> properties, string entityFolder)
        {
            var queriesFolder = Path.Combine(entityFolder, "Queries");
            Directory.CreateDirectory(queriesFolder);

            var className = $"{entity.Name}Dto";
            var builder = new StringBuilder();

            builder.AppendLine("using Application.Common.Interfaces;");
            builder.AppendLine("using Application.Common.Mappings;");
            builder.AppendLine("using Domain.Entities;");
            builder.AppendLine("using Mapster;");
            builder.AppendLine();
            builder.AppendLine($"namespace Application.{entity.Name.Pluralize()}.Queries;");
            builder.AppendLine();
            builder.AppendLine($"public class {className} : IMapFromType<{entity.Name}>");
            builder.AppendLine("{");
            builder.AppendLine("\tpublic string Id { get; set; } = null!;");

            foreach (var property in properties)
            {
                if (IsAuditableEntity(property.Name) || IsBaseEntity(property.Name))
                    continue;

                var propertyType = GetNullableType(property);
                builder.AppendLine($"\tpublic {propertyType} {property.Name} {{ get; set; }}");
            }

            builder.AppendLine();
            builder.AppendLine("\tpublic void Mapping(TypeAdapterConfig config, IEncryptionService encryptionService)");
            builder.AppendLine("\t{");
            builder.AppendLine($"\t\tconfig.NewConfig<{entity.Name}, {className}>()");
            builder.AppendLine("\t\t\t.Map(m => m.Id, s => encryptionService.UrlSafeEncryptAes(s.Id.ToString()));");
            builder.AppendLine("\t}");
            builder.AppendLine("}");

            var fileName = $"{className}.cs";
            var filePath = Path.Combine(queriesFolder, fileName);
            File.WriteAllText(filePath, builder.ToString());
        }

        private static void GenerateGetAllQuery(Type entity, IEnumerable<IProperty> properties, string entityFolder)
        {
            var queriesFolder = Path.Combine(entityFolder, "Queries", $"Get{entity.Name.Pluralize()}");
            Directory.CreateDirectory(queriesFolder);

            var className = $"Get{entity.Name.Pluralize()}Query";
            var dtoName = $"{entity.Name}Dto";
            var foreignKeys = properties.Where(p => p.IsForeignKey()).ToList();
            var builder = new StringBuilder();

            builder.AppendLine("using Application.Common.Interfaces;");
            builder.AppendLine();
            builder.AppendLine($"namespace Application.{entity.Name.Pluralize()}.Queries;");
            builder.AppendLine();

            if (foreignKeys.Any())
            {
                builder.AppendLine($"public record {className} : IRequest<List<{dtoName}>>");
                builder.AppendLine("{");
                foreach (var fk in foreignKeys)
                {
                    var fkType = GetOptionalNullableType(fk);
                    builder.AppendLine($"\tpublic {fkType} {fk.Name} {{ get; init; }}");
                }
                builder.AppendLine("}");
            }
            else
            {
                builder.AppendLine($"public record {className} : IRequest<List<{dtoName}>>;");
            }

            builder.AppendLine();
            builder.AppendLine($"internal class {className}Handler : IRequestHandler<{className}, List<{dtoName}>>");
            builder.AppendLine("{");
            builder.AppendLine("\tprivate readonly IApplicationDbContext _context;");
            builder.AppendLine("\tprivate readonly IMapper _mapper;");
            builder.AppendLine();
            builder.AppendLine($"\tpublic {className}Handler(IApplicationDbContext context, IMapper mapper)");
            builder.AppendLine("\t{");
            builder.AppendLine("\t\t_context = context;");
            builder.AppendLine("\t\t_mapper = mapper;");
            builder.AppendLine("\t}");
            builder.AppendLine();
            builder.AppendLine($"\tpublic async Task<List<{dtoName}>> Handle({className} request, CancellationToken cancellationToken)");
            builder.AppendLine("\t{");

            if (foreignKeys.Any())
            {
                builder.AppendLine($"\t\tvar query = _context.{entity.Name.Pluralize()}.AsQueryable();");
                builder.AppendLine();
                foreach (var fk in foreignKeys)
                {
                    builder.AppendLine($"\t\tif (request.{fk.Name} != null)");
                    builder.AppendLine("\t\t{");
                    builder.AppendLine($"\t\t\tquery = query.Where(x => x.{fk.Name} == request.{fk.Name});");
                    builder.AppendLine("\t\t}");
                    builder.AppendLine();
                }
                builder.AppendLine($"\t\treturn await query.ProjectTo<{dtoName}>(_mapper.Config).ToListAsync(cancellationToken);");
            }
            else
            {
                builder.AppendLine($"\t\treturn await _context.{entity.Name.Pluralize()}.ProjectTo<{dtoName}>(_mapper.Config).ToListAsync(cancellationToken);");
            }

            builder.AppendLine("\t}");
            builder.AppendLine("}");

            var fileName = $"{className}.cs";
            var filePath = Path.Combine(queriesFolder, fileName);
            File.WriteAllText(filePath, builder.ToString());
        }

        private static void GenerateGetByIdQuery(Type entity, IEnumerable<IProperty> properties, string entityFolder)
        {
            var queriesFolder = Path.Combine(entityFolder, "Queries", $"Get{entity.Name}ById");
            Directory.CreateDirectory(queriesFolder);

            var className = $"Get{entity.Name}ByIdQuery";
            var dtoName = $"{entity.Name}Dto";
            var builder = new StringBuilder();

            builder.AppendLine("using Application.Common.Interfaces;");
            builder.AppendLine();
            builder.AppendLine($"namespace Application.{entity.Name.Pluralize()}.Queries;");
            builder.AppendLine();
            builder.AppendLine($"public record {className} : IRequest<{dtoName}>");
            builder.AppendLine("{");
            builder.AppendLine("\tpublic string Id { get; init; } = null!;");
            builder.AppendLine("}");
            builder.AppendLine();
            builder.AppendLine($"internal class {className}Handler : IRequestHandler<{className}, {dtoName}>");
            builder.AppendLine("{");
            builder.AppendLine("\tprivate readonly IApplicationDbContext _context;");
            builder.AppendLine("\tprivate readonly IEncryptionService _encryptionService;");
            builder.AppendLine("\tprivate readonly IMapper _mapper;");
            builder.AppendLine();
            builder.AppendLine($"\tpublic {className}Handler(IApplicationDbContext context, IEncryptionService encryptionService, IMapper mapper)");
            builder.AppendLine("\t{");
            builder.AppendLine("\t\t_context = context;");
            builder.AppendLine("\t\t_encryptionService = encryptionService;");
            builder.AppendLine("\t\t_mapper = mapper;");
            builder.AppendLine("\t}");
            builder.AppendLine();
            builder.AppendLine($"\tpublic async Task<{dtoName}> Handle({className} request, CancellationToken cancellationToken)");
            builder.AppendLine("\t{");
            builder.AppendLine("\t\tvar id = _encryptionService.GetDecryptedId(request.Id);");
            builder.AppendLine($"\t\tvar entity = await _context.{entity.Name.Pluralize()}.FirstAsync(m => m.Id == id, cancellationToken);");
            builder.AppendLine($"\t\treturn _mapper.Map<{dtoName}>(entity);");
            builder.AppendLine("\t}");
            builder.AppendLine("}");

            var fileName = $"{className}.cs";
            var filePath = Path.Combine(queriesFolder, fileName);
            File.WriteAllText(filePath, builder.ToString());
        }

        private static void GenerateGetPagedQuery(Type entity, IEnumerable<IProperty> properties, string entityFolder)
        {
            var queriesFolder = Path.Combine(entityFolder, "Queries", $"Get{entity.Name.Pluralize()}Paged");
            Directory.CreateDirectory(queriesFolder);

            var className = $"Get{entity.Name.Pluralize()}PagedQuery";
            var dtoName = $"{entity.Name}Dto";
            var foreignKeys = properties.Where(p => p.IsForeignKey()).ToList();
            var builder = new StringBuilder();

            builder.AppendLine("using Application.Common.Interfaces;");
            builder.AppendLine("using Application.Common.Mappings;");
            builder.AppendLine("using Application.Common.Models;");
            builder.AppendLine();
            builder.AppendLine($"namespace Application.{entity.Name.Pluralize()}.Queries;");
            builder.AppendLine();
            builder.AppendLine($"public record {className} : IRequest<PaginatedList<{dtoName}>>");
            builder.AppendLine("{");
            builder.AppendLine("\tpublic int PageNumber { get; init; } = 1;");
            builder.AppendLine("\tpublic int PageSize { get; init; } = 10;");

            foreach (var fk in foreignKeys)
            {
                var fkType = GetOptionalNullableType(fk);
                builder.AppendLine($"\tpublic {fkType} {fk.Name} {{ get; init; }}");
            }

            builder.AppendLine("}");
            builder.AppendLine();
            builder.AppendLine($"internal class {className}Handler : IRequestHandler<{className}, PaginatedList<{dtoName}>>");
            builder.AppendLine("{");
            builder.AppendLine("\tprivate readonly IApplicationDbContext _context;");
            builder.AppendLine("\tprivate readonly IMapper _mapper;");
            builder.AppendLine();
            builder.AppendLine($"\tpublic {className}Handler(IApplicationDbContext context, IMapper mapper)");
            builder.AppendLine("\t{");
            builder.AppendLine("\t\t_context = context;");
            builder.AppendLine("\t\t_mapper = mapper;");
            builder.AppendLine("\t}");
            builder.AppendLine();
            builder.AppendLine($"\tpublic async Task<PaginatedList<{dtoName}>> Handle({className} request, CancellationToken cancellationToken)");
            builder.AppendLine("\t{");

            if (foreignKeys.Any())
            {
                builder.AppendLine($"\t\tvar query = _context.{entity.Name.Pluralize()}.AsQueryable();");
                builder.AppendLine();
                foreach (var fk in foreignKeys)
                {
                    builder.AppendLine($"\t\tif (request.{fk.Name} != null)");
                    builder.AppendLine("\t\t{");
                    builder.AppendLine($"\t\t\tquery = query.Where(x => x.{fk.Name} == request.{fk.Name});");
                    builder.AppendLine("\t\t}");
                    builder.AppendLine();
                }
                builder.AppendLine($"\t\treturn await query.ProjectTo<{dtoName}>(_mapper.Config).PaginatedListAsync(request.PageNumber, request.PageSize);");
            }
            else
            {
                builder.AppendLine($"\t\treturn await _context.{entity.Name.Pluralize()}.ProjectTo<{dtoName}>(_mapper.Config).PaginatedListAsync(request.PageNumber, request.PageSize);");
            }

            builder.AppendLine("\t}");
            builder.AppendLine("}");

            var fileName = $"{className}.cs";
            var filePath = Path.Combine(queriesFolder, fileName);
            File.WriteAllText(filePath, builder.ToString());
        }
        #endregion
    }
}