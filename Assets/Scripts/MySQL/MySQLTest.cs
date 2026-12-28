using System;
using MySqlConnector;
using UnityEngine;

public sealed class MySQLTest : MonoBehaviour
{
    [SerializeField]
    private string connectionString =
        "Server=127.0.0.1;Port=3306;Database=weapon_system;" +
        "User ID=weapon_app;Password=Weapon_App_2026_ChangeMe;" +
        "SslMode=None;ConnectionTimeout=5;DefaultCommandTimeout=5;";

    private async void Start()
    {
        try
        {
            await using MySqlConnection connection = new MySqlConnection(connectionString);//创建连接对象
            await connection.OpenAsync();//异步建立 TCP 连接、进行 MySQL 握手和账号认证
            Debug.Log("MySQL 已连接，服务器版本：" + connection.ServerVersion);

            // 查询
            await using (MySqlCommand readCommand = new MySqlCommand(
                "SELECT id, name, damage FROM weapon_profiles ORDER BY id;", connection))//创建查询命令
            await using (MySqlDataReader reader = await readCommand.ExecuteReaderAsync())//异步查询，返回值存入reader
            {
                while (await reader.ReadAsync())
                {
                    Debug.Log(
                        $"|id={reader.GetInt64(0)} |" +
                        $"name={reader.GetString(1)}| " +
                        $"damage={reader.GetInt32(2)}|\n");
                }
            }

            // 参数化写入
            const string sql = @"
                INSERT INTO weapon_profiles (name, damage)
                VALUES (@name, @damage)
                ON DUPLICATE KEY UPDATE damage = VALUES(damage);";

            await using MySqlCommand writeCommand = new MySqlCommand(sql, connection);//创建写入命令 
            writeCommand.Parameters.AddWithValue("@name", "测试武器");
            writeCommand.Parameters.AddWithValue("@damage", 35);

            int affected = await writeCommand.ExecuteNonQueryAsync();//异步执行写入，返回受影响行数
            Debug.Log("写入完成，受影响行数：" + affected);
        }
        catch (Exception ex)
        {
            Debug.LogException(ex);
        }
    }
}