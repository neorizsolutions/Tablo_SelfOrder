using System;
using System.Data;
using Npgsql;
using System.Text.Json;
using System.Collections.Generic;

class Program
{
    static void Main(string[] args)
    {
        string connectionString = "Host=localhost;Database=tablo;Username=postgres;Password=postgres";
        
        try
        {
            using var connection = new NpgsqlConnection(connectionString);
            connection.Open();
            
            var cmd = new NpgsqlCommand(@"
                SELECT 
                    r.""Id"", 
                    r.""Name"", 
                    r.""IsActive"", 
                    r.""AccessStatus"", 
                    r.""QrToken"",
                    r.""CreatedUtc"" as ""CreatedAt"",
                    (SELECT COUNT(*) FROM employees e WHERE e.""RestaurantId"" = r.""Id"") as ""EmployeeCount"",
                    (SELECT COUNT(*) FROM menu_categories mc WHERE mc.""RestaurantId"" = r.""Id"") as ""CategoryCount"",
                    (SELECT COUNT(*) FROM menu_items mi WHERE mi.""RestaurantId"" = r.""Id"") as ""MenuItemCount"",
                    (SELECT COUNT(*) FROM orders o WHERE o.""RestaurantId"" = r.""Id"") as ""OrderCount"",
                    (SELECT COUNT(*) FROM payments p WHERE p.""RestaurantId"" = r.""Id"") as ""PaymentCount"",
                    (SELECT COUNT(*) FROM ""AuditLogs"" al WHERE al.""RestaurantId"" = r.""Id"") as ""AuditCount""
                FROM restaurants r
            ", connection);
            
            using var rReader = cmd.ExecuteReader();
            var restaurants = new List<Dictionary<string, object>>();
            
            while (rReader.Read())
            {
                var dict = new Dictionary<string, object>();
                for (int i = 0; i < rReader.FieldCount; i++)
                {
                    dict[rReader.GetName(i)] = rReader.GetValue(i);
                }
                restaurants.Add(dict);
            }
            
            Console.WriteLine(JsonSerializer.Serialize(restaurants, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch (Exception ex)
        {
            Console.WriteLine("Error: " + ex.Message);
        }
    }
}
