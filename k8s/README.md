# SellerHub – Kubernetes Zero Downtime Deployment

> **TV3 – Trungkomono** | Issue: [#24](https://github.com/luongqhhe181484-dev/project222/issues/24)

## Cơ chế Zero Downtime

| Cơ chế | File | Mô tả |
|--------|------|-------|
| **RollingUpdate** `maxUnavailable: 0` | `deployment.yaml` | Không tắt pod cũ trước khi pod mới sẵn sàng |
| **Readiness Probe** | `deployment.yaml` | Kubernetes chỉ route traffic vào pod khi `/health/ready` trả về 200 |
| **Liveness Probe** | `deployment.yaml` | Tự restart pod bị treo hoặc crash |
| **PreStop Hook** `sleep 5s` | `deployment.yaml` | Load balancer kịp dừng route traffic trước khi pod tắt |
| **minReadySeconds: 10** | `deployment.yaml` | Pod phải stable 10s trước khi rolling tiếp |
| **terminationGracePeriodSeconds: 30** | `deployment.yaml` | Pod hoàn thành request đang xử lý trong 30s trước khi tắt |
| **PodDisruptionBudget** `minAvailable: 2` | `pdb.yaml` | Luôn có ít nhất 2 pod khi node maintenance |
| **HPA** min=3 max=10 | `hpa.yaml` | Tự scale theo CPU/RAM, scale down chậm (tránh kill mid-request) |
| **Pod Anti-Affinity** | `deployment.yaml` | Phân phối pod ra các node khác nhau |

## Cấu trúc file

```
k8s/
├── namespace.yaml     # Namespace: sellerhub
├── configmap.yaml     # ConfigMap + Secret (env vars, connection string)
├── deployment.yaml    # Deployment với rolling update + health probes
├── service.yaml       # ClusterIP Service (port 80 → 8080)
├── ingress.yaml       # Nginx Ingress (host: sellerhub.local)
├── hpa.yaml           # HorizontalPodAutoscaler (3–10 replicas)
└── pdb.yaml           # PodDisruptionBudget (minAvailable: 2)
```

## Điều kiện cần trong ứng dụng

Thêm Health Check endpoints vào `Program.cs`:

```csharp
builder.Services.AddHealthChecks()
    .AddSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")!);

app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready")
});
app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = _ => false   // chỉ kiểm tra app còn sống
});
```

## Deploy lần đầu

```bash
# 1. Tạo namespace và config
kubectl apply -f k8s/namespace.yaml
kubectl apply -f k8s/configmap.yaml

# 2. Deploy app
kubectl apply -f k8s/deployment.yaml
kubectl apply -f k8s/service.yaml
kubectl apply -f k8s/ingress.yaml
kubectl apply -f k8s/hpa.yaml
kubectl apply -f k8s/pdb.yaml

# 3. Kiểm tra
kubectl get pods -n sellerhub
kubectl rollout status deployment/sellerhub-app -n sellerhub
```

## Zero Downtime Update (rolling deploy)

```bash
# Cập nhật image version mới
kubectl set image deployment/sellerhub-app \
  sellerhub=sellerhub/app:v1.1.0 -n sellerhub

# Theo dõi tiến trình rolling update
kubectl rollout status deployment/sellerhub-app -n sellerhub

# Nếu có lỗi → rollback ngay về version trước
kubectl rollout undo deployment/sellerhub-app -n sellerhub
```

## Kiểm tra zero downtime bằng JMeter

Chạy kịch bản TC04 từ `jmeter/SellerHub_LoadTest.jmx` trong lúc rolling update:

```bash
# Terminal 1: deploy version mới
kubectl set image deployment/sellerhub-app sellerhub=sellerhub/app:v1.1.0 -n sellerhub

# Terminal 2: chạy JMeter stress test đồng thời
jmeter -n -t jmeter/SellerHub_LoadTest.jmx -l jmeter/results/rolling-update.jtl

# Mục tiêu: 0 lỗi HTTP 5xx trong suốt quá trình deploy
```

## Ngưỡng chấp nhận

```
- 0 request lỗi HTTP 500/502/503 trong suốt rolling update
- Rolling update hoàn thành trong < 5 phút (3 replicas)
- Rollback hoàn thành trong < 2 phút nếu cần
```
