using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class carPoolManagerX : MonoBehaviour
{
    public static carPoolManagerX Instance;

    [Header("Car Prefabs Base")]
    public GameObject carsPreBase;

    private GameObject[] carsPre;
    private GameObject[] pool = new GameObject[60];
    private int currentPoolIndex = 0;

    private float coolDown = 3f;
    private float[] carGenPosition = { -11.2f, 3.1f };

    // Line ID -> spawn queue
    public Dictionary<int, Queue<SpawnRequest>> lineQueues = new Dictionary<int, Queue<SpawnRequest>>();
    public Dictionary<int, bool> lineProcessing = new Dictionary<int, bool>();

    // Ayný ID için birden fazla Manage coroutine çalýþmasýný önlemek için set
    private HashSet<int> manageCoroutineSet = new HashSet<int>();

    [System.Serializable]
    public class SpawnRequest
    {
        public int type;
        public int speed;
        public Transform parent;
        public Vector3 pos;
        public SpawnRequest(int type, int speed, Transform parent, Vector3 pos)
        {
            this.type = type;
            this.speed = speed;
            this.parent = parent;
            this.pos = pos;
        }
    }

    private void Awake()
    {
        Instance = this;
        // Prefab listesi boþ mu kontrolü (Error handling)
        if (carsPreBase == null || carsPreBase.transform.childCount == 0)
        {
            Debug.LogError("Car Prefabs Base atanmamýþ veya içi boþ!");
            return;
        }

        int amount = carsPreBase.transform.childCount;
        carsPre = new GameObject[amount];
        for (int i = 0; i < amount; i++)
            carsPre[i] = carsPreBase.transform.GetChild(i).gameObject;
    }

    private void Start()
    {
        SetupPool();

        // Ýlk baþlangýçta mevcut paketleri kontrol et
        if (RoadPackage.Instance != null)
        {
            foreach (var kvp in RoadPackage.Instance.packages)
            {
                int lineID = kvp.Key;
                var pack = kvp.Value;

                if (!lineQueues.ContainsKey(lineID))
                    lineQueues[lineID] = new Queue<SpawnRequest>();

                if (!lineProcessing.ContainsKey(lineID))
                    lineProcessing[lineID] = false;

                if (pack != null && pack.lineMode != 2)
                    StartCoroutine(ManageLineSpawn(lineID));
            }
        }

        // Sürekli tarayýcý baþlat
        StartCoroutine(MonitorPackages());
    }

    private void SetupPool()
    {
        int poolIndex = 0;
        // Havuzu doldururken hata almamak için carsPre kontrolü
        if (carsPre == null || carsPre.Length == 0) return;

        for (int i = 0; i < carsPre.Length; i++)
        {
            for (int j = 0; j < 10; j++)
            {
                if (poolIndex >= pool.Length) break; // Array index out of range korumasý

                GameObject car = Instantiate(carsPre[i]);
                car.SetActive(false);

                // Shuffle (Karýþtýrma) mantýðý
                int random = Random.Range(0, poolIndex + 1);
                if (poolIndex > 0 && random != poolIndex)
                {
                    pool[poolIndex] = pool[random];
                    pool[random] = car;
                }
                else
                {
                    pool[poolIndex] = car;
                }
                poolIndex++;
            }
        }
        Debug.Log("Car pool ready and shuffled!");
    }

    // --- PAUSE SÝSTEMÝ ÝÇÝN DÜZENLENMÝÞ MONITOR ---
    private IEnumerator MonitorPackages()
    {
        var wait = new WaitForSeconds(0.5f);
        while (true)
        {
            // 1. PAUSE KONTROLÜ: Eðer oyun duraklatýldýysa döngü burada bekler.
            // yield break yapmýyoruz, sadece null döndürerek bir sonraki frame'e geçiyoruz.
            while (GlobalData.paused)
            {
                yield return null;
            }

            if (RoadPackage.Instance != null)
            {
                // Yeni paketleri yakala
                // Not: Dictionary üzerinde foreach dönerken collection modify hatasý almamak için
                // Keys'i bir listeye alýp dönmek daha güvenlidir, ama RoadPackage yapýsýný bilmediðimden
                // standart foreach býrakýyorum. Hata alýrsan .ToList() ekle.
                foreach (var kvp in RoadPackage.Instance.packages)
                {
                    int lineID = kvp.Key;
                    var pack = kvp.Value;

                    if (pack == null || pack.road == null) continue;

                    if (!lineQueues.ContainsKey(lineID))
                        lineQueues[lineID] = new Queue<SpawnRequest>();

                    if (!lineProcessing.ContainsKey(lineID))
                        lineProcessing[lineID] = false;

                    if (pack.lineMode != 2 && !IsManageCoroutineRunningFor(lineID))
                    {
                        StartCoroutine(ManageLineSpawn(lineID));
                    }
                }

                // Silinmiþ paketleri temizle
                var knownIds = lineQueues.Keys.ToList();
                foreach (int knownId in knownIds)
                {
                    if (!RoadPackage.Instance.packages.ContainsKey(knownId))
                    {
                        lineQueues[knownId].Clear();
                        lineQueues.Remove(knownId);
                        if (lineProcessing.ContainsKey(knownId))
                            lineProcessing.Remove(knownId);

                        Debug.Log($"[carPoolManagerX] Removed tracking for line {knownId} (pack gone).");
                    }
                }
            }
            yield return wait;
        }
    }

    private bool IsManageCoroutineRunningFor(int lineID) => manageCoroutineSet.Contains(lineID);

    // --- PAUSE SÝSTEMÝ ÝÇÝN DÜZENLENMÝÞ MANAGE ---
    private IEnumerator ManageLineSpawn(int lineID)
    {
        if (manageCoroutineSet.Contains(lineID)) yield break;
        manageCoroutineSet.Add(lineID);

        // Baþlangýç kontrolü
        if (!RoadPackage.Instance.packages.TryGetValue(lineID, out var initialPack) || initialPack.lineMode == 2 || initialPack.road == null)
        {
            manageCoroutineSet.Remove(lineID);
            yield break;
        }

        // Ýlk yoðunluk kadar spawn isteði at
        int initialDensity = initialPack.lineDensity;
        for (int i = 0; i < initialDensity; i++)
            EnqueueSpawnRequest(lineID); // Enqueue metodu içinde pause kontrolü var

        while (true)
        {
            // 2. PAUSE KONTROLÜ: Yönetici döngü de pause anýnda beklemeli.
            // Bu sayede gereksiz density hesaplamalarý ve iþlemci yükü durur.
            while (GlobalData.paused)
            {
                yield return null;
            }

            if (!RoadPackage.Instance.packages.TryGetValue(lineID, out var pack) || pack.lineMode == 2 || pack.road == null)
            {
                Debug.Log($"[ManageLineSpawn] Stopping spawn for line {lineID} (pack missing/invalid).");
                break;
            }

            // Eksik araç varsa sýraya ekle
            if (pack.activeCarCount < pack.lineDensity)
            {
                EnqueueSpawnRequest(lineID);
            }

            yield return new WaitForSeconds(0.5f);
        }
        manageCoroutineSet.Remove(lineID);
    }

    private void EnqueueSpawnRequest(int lineID)
    {
        // 3. PAUSE KONTROLÜ (Kuyruk Þiþmesini Önleme):
        // Oyun durmuþsa yeni istek ekleme. Bu çok önemlidir.
        // Eðer bunu yapmazsan pause süresince ManageLineSpawn sürekli istek atar,
        // unpause yaptýðýnda 50 tane araç ayný anda çýkmaya çalýþýr.
        if (GlobalData.paused) return;

        if (!lineQueues.ContainsKey(lineID) || !lineProcessing.ContainsKey(lineID))
            return;

        if (!RoadPackage.Instance.packages.TryGetValue(lineID, out var pack) || pack.road == null)
            return;

        var request = new SpawnRequest(
            pack.lineMode,
            pack.lineSpeed,
            pack.road.transform,
            new Vector3(carGenPosition[0], carGenPosition[1], 0)
        );

        lineQueues[lineID].Enqueue(request);

        if (!lineProcessing[lineID])
        {
            lineProcessing[lineID] = true;
            StartCoroutine(ProcessLineQueue(lineID));
        }
    }

    // --- PAUSE SÝSTEMÝ ÝÇÝN DÜZENLENMÝÞ PROCESS (EN KRÝTÝK YER) ---
    private IEnumerator ProcessLineQueue(int lineID)
    {
        while (lineQueues.ContainsKey(lineID) && lineQueues[lineID].Count > 0)
        {
            // 4. PAUSE KONTROLÜ (Üst Üste Binmeyi Önleme):
            // Burasý en kritik nokta. Eðer oyun pause ise ve biz aracý spawn edersek,
            // araç hareket etmez (çünkü carMove scripti pause'da duruyordur).
            // Sonra döngü devam eder, ikinci aracý spawn eder, o da hareket etmez.
            // Sonuç: Ýç içe girmiþ araçlar.
            // ÇÖZÜM: Pause kalkana kadar burada bekle, hiç spawn etme.
            while (GlobalData.paused)
            {
                yield return null;
            }

            // Queue boþalmýþ olabilir, tekrar kontrol et
            if (lineQueues[lineID].Count == 0) break;

            SpawnRequest request = lineQueues[lineID].Dequeue();

            if (request.parent == null)
            {
                Debug.LogWarning($"Parent is null, skipping spawn for line {lineID}");
                continue;
            }

            GameObject car = GetCarFromPool();
            if (car != null)
            {
                car.transform.SetParent(request.parent, false);

                // Paketi son bir kez kontrol et
                if (!RoadPackage.Instance.packages.TryGetValue(lineID, out var pack) || pack.road == null)
                {
                    car.SetActive(false);
                    continue;
                }

                SetupCar(car, request.pos, request.type, request.speed, lineID);
                pack.activeCarCount++;
            }

            // 5. BEKLEME SÜRESÝ (Cooldown):
            // Normalde WaitForSeconds(coolDown) kullanýrýz.
            // Ancak pause sýrasýnda zamaný durdurmuyorsak (Time.timeScale = 1 ise),
            // WaitForSeconds arka planda akmaya devam eder.
            // Pause bitince araçlar hemen peþ peþe çýkabilir.
            // Daha güvenli bir bekleme için "Pause sýrasýnda saymayan" bir zamanlayýcý:

            float timer = 0f;
            while (timer < coolDown)
            {
                // Eðer pause deðilse süreyi ilerlet
                if (!GlobalData.paused)
                {
                    timer += Time.deltaTime;
                }
                // Pause ise hiçbir þey yapma, bekle (zaman ilerlemesin)
                yield return null;
            }
        }

        if (lineProcessing.ContainsKey(lineID))
            lineProcessing[lineID] = false;
    }

    public void SetupCar(GameObject car, Vector3 coord, int type, int speed, int lineID)
    {
        car.transform.localPosition = coord;

        // Güvenlik kontrolü: Child objeler var mý?
        Transform t0 = car.transform.Find("0");
        Transform t1 = car.transform.Find("1");
        if (t0) t0.gameObject.SetActive(type == 0);
        if (t1) t1.gameObject.SetActive(type == 1);

        Transform t0x0 = car.transform.Find("0x0");
        Transform t1x1 = car.transform.Find("1x1");

        if (t0x0)
        {
            t0x0.gameObject.SetActive(true);
            t0x0.tag = "carCollider";
        }
        if (t1x1)
        {
            t1x1.gameObject.SetActive(true);
            t1x1.tag = "carCollider";
        }

        string[] colliderNames = { "0x0", "1x1" };
        foreach (string colName in colliderNames)
        {
            Transform colTransform = car.transform.Find(colName);
            if (colTransform == null) continue;

            var script = colTransform.GetComponent<carMoveAttchForCollýder>();
            if (colName == type + "x" + type)
            {
                if (script == null) colTransform.gameObject.AddComponent<carMoveAttchForCollýder>();
                else script.enabled = true;
            }
            else
            {
                if (script != null) script.enabled = false;
            }
        }

        carMove move = car.GetComponent<carMove>();
        if (move != null)
        {
            move.speed = speed;
            move.originalStartPos = coord;
            move.linetype = type;
            move.lineIndex = lineID;
        }

        car.SetActive(true);
    }

    public GameObject GetCarFromPool()
    {
        for (int i = 0; i < pool.Length; i++)
        {
            int index = (currentPoolIndex + i) % pool.Length;
            if (pool[index] != null && !pool[index].activeInHierarchy)
            {
                currentPoolIndex = (index + 1) % pool.Length;
                return pool[index];
            }
        }
        Debug.LogWarning("No free cars left in the pool!");
        return null;
    }

    public void ReturnCarToPool(GameObject car, int lineID, Vector3 pos, bool respawn = true)
    {
        if (RoadPackage.Instance.packages.TryGetValue(lineID, out var pack))
        {
            pack.activeCarCount = Mathf.Max(0, pack.activeCarCount - 1);
        }

        car.SetActive(false);
        car.transform.SetParent(null);

        // Respawn isteði atýlacaksa yine pause kontrolünden geçecek
        if (respawn)
        {
            EnqueueSpawnRequest(lineID);
        }
    }
}
