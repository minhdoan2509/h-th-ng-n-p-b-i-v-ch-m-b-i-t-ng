# Đề tài 15 — Hệ thống nộp bài và chấm bài tự động (.NET 10)

Hệ thống cho phép sinh viên tra cứu bài tập, nộp bài, đẩy yêu cầu chấm qua RabbitMQ đến Grading Worker để chấm tự động giả lập, lưu điểm và nhận xét vào PostgreSQL, đồng thời gửi thông báo realtime đến sinh viên qua Notification Service (SignalR).

## Kiến trúc hệ thống

```text
Student Client (Web UI) -> Submission API -> RabbitMQ (submission.created) -> Grading Worker
        ^                        |                                                  |
        |                        +------------------> PostgreSQL <------------------+
        |                                                 ^                         |
        +----------- SignalR <---- Notification Service <-+--- RabbitMQ (submission.graded)
```

## Cấu trúc dự án

- `src/GradingSystem.Shared`: Entities (`Student`, `Assignment`, `Submission`, `NotificationLog`), `GradingDbContext` (kèm seed data mẫu), `RabbitMqHelper`, DTOs và `SimulatedGrader`.
- `src/SubmissionApi`: REST API + phục vụ giao diện Student Client (`wwwroot/index.html`) ở cổng `5001`.
- `src/GradingWorker`: Worker Service lắng nghe queue `submission.created`, chấm tự động giả lập, cập nhật DB và phát sự kiện `submission.graded`.
- `src/NotificationService`: SignalR Hub (`/hubs/notifications`) + consumer lắng nghe `submission.graded`, lưu `NotificationLog` và đẩy thông báo realtime về trình duyệt ở cổng `5002`.
- `tests/GradingSystem.Tests`: Unit tests cho logic chấm tự động giả lập.

## API tối thiểu

- `GET /assignments` — Tra cứu danh sách bài tập
- `POST /assignments/{id}/submissions` — Nộp bài cho bài tập (trạng thái ban đầu `Submitted`, đẩy event vào RabbitMQ)
- `GET /submissions/{id}` — Tra cứu chi tiết bài nộp và kết quả chấm
- `GET /students/{studentId}/submissions` — Tra cứu danh sách bài nộp của sinh viên
- Endpoint hỗ trợ UI: `GET /students`, `GET /config`, `GET /health`

## Chạy toàn bộ hệ thống bằng Docker Compose

```bash
docker compose up --build -d
```

- Giao diện Student Client & Submission API: `http://localhost:5001`
- Notification Service (SignalR Hub): `http://localhost:5002/hubs/notifications`
- RabbitMQ Management UI: `http://localhost:15672` (`guest` / `guest`)

## Chạy unit tests với .NET 10 SDK (qua Docker)

```bash
docker run --rm -v "${PWD}:/src" -w /src mcr.microsoft.com/dotnet/sdk:10.0 dotnet test GradingSystem.slnx
```
