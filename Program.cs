using Microsoft.Data.SqlClient;
using System.Data;

class Program
{
    static void Main()
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;

        string connectionString = "Server=localhost; Database=Store; Integrated Security=True; TrustServerCertificate=True;";

        string currentTable = string.Empty;

        SelectTables(connectionString, ref currentTable);

        Menu(connectionString, currentTable);

        Console.ReadLine();
    }

    static void SelectTables(string connectionString, ref string currentTable)
    {
        Console.Clear();

        using (SqlConnection connection = new SqlConnection(connectionString))
        {
            connection.Open();
            DataTable tables = connection.GetSchema("Tables");

            Console.WriteLine("Список таблиц: ");
            for (int i = 0; i < tables.Rows.Count; i++)
            {
                Console.WriteLine($"{i + 1}. {tables.Rows[i]["TABLE_NAME"]}");
            }

            Console.Write("\nВведите номер таблицы: ");
            if (int.TryParse(Console.ReadLine(), out int tableIndex) && tableIndex > 0 && tableIndex <= tables.Rows.Count)
            {
                currentTable = tables.Rows[tableIndex - 1]["TABLE_NAME"].ToString();
                Console.WriteLine($"Вы выбрали таблицу: {currentTable}");
            }
            else
            {
                Console.WriteLine("Некорректный ввод.");
            }
        }
    }

    static void Menu(string connectionString, string currentTable)
    {
        List<string> menuStrings = ["Показать структуру таблицы.",
                                    "SELECT *",
                                    "INSERT",
                                    "UPDATE",
                                    "DELETE",
                                    "Вернуться."];

        for (int i = 0; i < menuStrings.Count; i++)
        {
            Console.WriteLine(i + 1 + ". " + menuStrings[i]);
        }

        Console.Write("\nВведите номер пункта меню: ");
        switch (int.Parse(Console.ReadLine()))
        {
            case 1:
                ShowStructure(connectionString, currentTable);
                break;
            case 2:
                SelectAll(connectionString, currentTable);
                break;
            case 3:
                InsertRow(connectionString, currentTable);
                break;
            case 4:
                UpdateRow(connectionString, currentTable);
                break;
            case 5:
                DeleteRow(connectionString, currentTable);
                break;
            case 6:
                SelectTables(connectionString, ref currentTable);
                break;

            default:
                break;
        }
    }

    static void ShowStructure(string connectionString, string currentTable)
    {
        using (SqlConnection connection = new SqlConnection(connectionString))
        {
            connection.Open();

            string query = $@"
                SELECT COLUMN_NAME, DATA_TYPE 
                FROM INFORMATION_SCHEMA.COLUMNS 
                WHERE TABLE_NAME = @TableName";

            using (SqlCommand command = new SqlCommand(query, connection))
            {
                command.Parameters.AddWithValue("@TableName", currentTable);

                using (SqlDataReader reader = command.ExecuteReader())
                {
                    Console.WriteLine($"Структура таблицы {currentTable}:");
                    while (reader.Read())
                    {
                        string columnName = reader["COLUMN_NAME"].ToString();
                        string dataType = reader["DATA_TYPE"].ToString();
                        Console.WriteLine($"{columnName} - {dataType}");
                    }
                }
            }
        }
    }

    static void SelectAll(string connectionString, string currentTable)
    {
        using (SqlConnection connection = new SqlConnection(connectionString))
        {
            connection.Open();

            string query = $@"
                    DECLARE @sql NVARCHAR(MAX);
                    SET @sql = 'SELECT * FROM ' + QUOTENAME(@TableName);
                    EXEC sp_executesql @sql;
                    ";

            using (SqlCommand command = new SqlCommand(query, connection))
            {
                command.Parameters.AddWithValue("@TableName", currentTable);

                using (SqlDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        for (int i = 0; i < reader.FieldCount; i++)
                        {
                            Console.Write(reader[i] + "\t");
                        }
                        Console.WriteLine();
                    }
                }
            }
        }
    }

    static void InsertRow(string connectionString, string currentTable)
    {
        using (SqlConnection connection = new SqlConnection(connectionString))
        {
            connection.Open();

            string columnQuery = "SELECT COLUMN_NAME FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = @TableName";

            using (SqlCommand columnCommand = new SqlCommand(columnQuery, connection))
            {
                columnCommand.Parameters.AddWithValue("@TableName", currentTable);

                List<string> columns = new List<string>();

                using (SqlDataReader reader = columnCommand.ExecuteReader())
                {
                    if (!reader.HasRows)
                    {
                        Console.WriteLine("Таблица не найдена.");
                        return;
                    }

                    Console.WriteLine("Введите значения столбцов: ");

                    while (reader.Read())
                    {
                        columns.Add(reader.GetString(0));
                    }
                }

                if (columns.Count == 0)
                {
                    Console.WriteLine("В таблице нет колонок.");
                    return;
                }

                List<string> values = new List<string>();
                foreach (string column in columns)
                {
                    Console.Write($"{column}: ");
                    values.Add($"'{Console.ReadLine()}'");
                }

                string insertQuery = $"INSERT INTO {currentTable} ({string.Join(", ", columns)}) VALUES ({string.Join(", ", values)})";

                using (SqlCommand insertCommand = new SqlCommand(insertQuery, connection))
                {
                    insertCommand.ExecuteNonQuery();
                    Console.WriteLine("Строка добавлена.");
                }
            }
        }
    }

    static void UpdateRow(string connectionString, string currentTable)
    {
        Console.Write("Введите ID: ");
        string id = Console.ReadLine();

        using (SqlConnection connection = new SqlConnection(connectionString))
        {
            connection.Open();

            string columnQuery = @"
                SELECT COLUMN_NAME 
                FROM INFORMATION_SCHEMA.COLUMNS 
                WHERE TABLE_NAME = @TableName AND COLUMN_NAME <> 'id'";

            using (SqlCommand columnCommand = new SqlCommand(columnQuery, connection))
            {
                columnCommand.Parameters.AddWithValue("@TableName", currentTable);

                List<string> columns = new List<string>();

                using (SqlDataReader reader = columnCommand.ExecuteReader())
                {
                    if (!reader.HasRows)
                    {
                        Console.WriteLine("Таблица не найдена.");
                        return;
                    }

                    while (reader.Read())
                    {
                        columns.Add(reader.GetString(0));
                    }
                }

                if (columns.Count == 0)
                {
                    Console.WriteLine("В таблице нет колонок для обновления.");
                    return;
                }

                List<string> setClauses = new List<string>();
                foreach (string column in columns)
                {
                    Console.Write($"{column} (новое значение): ");
                    string newValue = Console.ReadLine();
                    setClauses.Add($"{column} = '{newValue}'");
                }

                string updateQuery = $"UPDATE {currentTable} SET {string.Join(", ", setClauses)} WHERE id = @Id";

                using (SqlCommand updateCommand = new SqlCommand(updateQuery, connection))
                {
                    updateCommand.Parameters.AddWithValue("@Id", id);
                    int rowsAffected = updateCommand.ExecuteNonQuery();

                    if (rowsAffected > 0)
                    {
                        Console.WriteLine("Строка обновлена.");
                    }
                    else
                    {
                        Console.WriteLine("Строка не найдена.");
                    }
                }
            }
        }
    }

    static void DeleteRow(string connectionString, string currentTable)
    {
        Console.Write("Введите ID: ");
        string id = Console.ReadLine();

        using (SqlConnection connection = new SqlConnection(connectionString))
        {
            connection.Open();

            string query = $"DELETE FROM {currentTable} WHERE id = @Id";

            using (SqlCommand command = new SqlCommand(query, connection))
            {
                command.Parameters.AddWithValue("@Id", id);

                int rowsAffected = command.ExecuteNonQuery();

                if (rowsAffected > 0)
                {
                    Console.WriteLine("Строка удалена.");
                }
                else
                {
                    Console.WriteLine("Строка не найдена.");
                }
            }
        }
    }
}
