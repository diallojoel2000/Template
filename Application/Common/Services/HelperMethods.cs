using LinqKit;
using System.Linq.Expressions;
using System.Reflection;


namespace Application.Common.Services;
public static class HelperMethods
{
    public static Expression<Func<T, bool>> Search<T>(this string searchValue, params string[] propertyNames)
    {
        var predicate = PredicateBuilder.New<T>(true);

        if (!string.IsNullOrWhiteSpace(searchValue) && propertyNames != null && propertyNames.Length > 0)
        {
            var searchTerms = searchValue.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToList().ConvertAll(x => x.ToLower());
            var parameter = Expression.Parameter(typeof(T), "entity");

            foreach (var propertyName in propertyNames)
            {
                var propertyInfo = typeof(T).GetProperty(propertyName, BindingFlags.IgnoreCase | BindingFlags.Public | BindingFlags.Instance);

                if (propertyInfo != null && (propertyInfo.PropertyType == typeof(string) || propertyInfo.PropertyType.IsValueType || (Nullable.GetUnderlyingType(propertyInfo.PropertyType) != null && Nullable.GetUnderlyingType(propertyInfo.PropertyType) == typeof(string))))
                {
                    Expression propertyExpression = Expression.Property(parameter, propertyInfo);

                    // Convert to string for consistent searching
                    if (propertyInfo.PropertyType != typeof(string))
                    {
                        propertyExpression = Expression.Call(propertyExpression, "ToString", Type.EmptyTypes);
                    }

                    // Make it lowercase for case-insensitive search
                    var toLowerMethod = typeof(string).GetMethod("ToLower", Type.EmptyTypes);
                    Expression lowerCaseProperty = Expression.Call(propertyExpression, toLowerMethod);

                    foreach (var searchTerm in searchTerms)
                    {
                        var searchTermExpression = Expression.Constant(searchTerm);
                        var containsMethod = typeof(string).GetMethod("Contains", new[] { typeof(string) });
                        var containsCall = Expression.Call(lowerCaseProperty, containsMethod, searchTermExpression);

                        predicate = predicate.Or(Expression.Lambda<Func<T, bool>>(containsCall, parameter));
                    }
                }
                else
                {
                    // Handle cases where the property doesn't exist or is not a string (or convertible to string)
                    // You might want to log a warning or throw an exception depending on your needs.
                    Console.WriteLine($"Warning: Property '{propertyName}' not found or not a string/convertible to string on type '{typeof(T).Name}'.");
                }
            }
        }

        return predicate;
    }
}
