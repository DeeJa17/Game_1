using UnityEngine;
using System.IO.Ports;
using System.Threading;

public class HardwareSerialReceiver : MonoBehaviour
{
    // ตั้งค่าพอร์ตให้ตรงกับที่บอร์ด Arduino/ESP32เสียบอยู่ (เช่น "COM3")
    public string portName = "COM3";
    public int baudRate = 9600;

    private SerialPort stream;
    private string receivedString = "";
    private Thread readThread;
    private bool isRunning = false;

    // เก็บค่าล่าสุดที่อ่านได้ เพื่อให้สคริปต์เกมอื่นดึงไปใช้
    [HideInInspector] public int lastIndex = -1;
    [HideInInspector] public float lastWeight = 0f;
    [HideInInspector] public bool newDataReceived = false;

    void Start()
    {
        OpenConnection();
    }

    void OpenConnection()
    {
        stream = new SerialPort(portName, baudRate);
        stream.ReadTimeout = 50;
        try
        {
            stream.Open();
            isRunning = true;
            readThread = new Thread(ReadDataThread);
            readThread.Start();
            Debug.Log("เชื่อมต่อ Serial Port สำเร็จ: " + portName);
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("ไม่สามารถเปิด Serial Port ได้ (กำลังใช้โหมดจำลองหรือยังไม่เสียบสาย): " + e.Message);
        }
    }

    void ReadDataThread()
    {
        while (isRunning && stream != null && stream.IsOpen)
        {
            try
            {
                receivedString = stream.ReadLine();
                newDataReceived = true;
            }
            catch (System.TimeoutException)
            {
                // Timeout ปกติเวลาไม่มีข้อมูลส่งมา
            }
            catch (System.Exception)
            {
                break;
            }
            Thread.Sleep(10);
        }
    }

    void Update()
    {
        // ถอดรหัสข้อมูลที่อ่านมาจาก Thread แยก
        if (newDataReceived)
        {
            ProcessData(receivedString);
            newDataReceived = false;
        }
    }

    void ProcessData(string data)
    {
        // สมมติข้อความที่ส่งมาจากบอร์ดคือ "0,45.5" (index,weight)
        string[] splitData = data.Split(',');
        if (splitData.Length >= 2)
        {
            if (int.TryParse(splitData[0], out int idx) && float.TryParse(splitData[1], out float wt))
            {
                lastIndex = idx;
                lastWeight = wt;

                // ส่งค่าต่อไปยังเกมที่กำลังเปิดอยู่ตาม Scene ปัจจุบัน
                DispatchToActiveGame(lastIndex, lastWeight);
            }
        }
    }

    void DispatchToActiveGame(int index, float weight)
    {
        // ค้นหา GameManager ใน Scene ปัจจุบันแล้วส่งค่าค่าน้ำหนักจริงเข้าไป
        MoleGameManager moleGame = Object.FindAnyObjectByType<MoleGameManager>();
        if (moleGame != null) { moleGame.OnHardwareStomped(index, weight); return; }

        FruitMemoryManager fruitGame = Object.FindAnyObjectByType<FruitMemoryManager>();
        if (fruitGame != null) { fruitGame.OnHardwarePressed(index, weight); return; }

        MathGameManager mathGame = Object.FindAnyObjectByType<MathGameManager>();
        if (mathGame != null) { mathGame.OnHardwarePressed(index, weight); return; }

        BoatDodgeManager boatGame = Object.FindAnyObjectByType<BoatDodgeManager>();
        if (boatGame != null) { boatGame.OnHardwareLane(index, weight); return; }
    }

    void OnApplicationQuit()
    {
        isRunning = false;
        if (readThread != null && readThread.IsAlive)
        {
            readThread.Join();
        }
        if (stream != null && stream.IsOpen)
        {
            stream.Close();
        }
    }
}