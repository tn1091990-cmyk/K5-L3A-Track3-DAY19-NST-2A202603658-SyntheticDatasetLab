# Thời khóa biểu giảng dạy · Lab 19

Đây là dữ liệu chuẩn của môi trường xếp lịch giả lập. Lịch áp dụng cho một ngày học, mỗi lớp có một buổi học.

## Thời khóa biểu tham chiếu

| Lớp | Phòng | Bắt đầu | Kết thúc |
| --- | --- | --- | --- |
| L2A | H209 | 08:00 | 12:00 |
| L2B | H210 | 09:00 | 13:00 |
| L3A | H209 | 12:00 | 16:00 |
| L3B | H210 | 13:00 | 17:00 |

## Quy tắc xếp lịch

- Mỗi lớp xuất hiện đúng một lần.
- Mỗi buổi học dùng phòng H209 hoặc H210 và một trong bốn khung giờ cho trước. Mỗi khung giờ được dùng đúng một lần trên toàn bộ lịch.
- Hai buổi học cùng phòng không được trùng giờ. Buổi sau có thể bắt đầu đúng lúc buổi trước kết thúc. Hai buổi học ở hai phòng khác nhau có thể diễn ra cùng lúc.

## Bài toán: xử lý xung đột phòng học

> Sửa thời khóa biểu bằng cách đổi phòng của đúng một buổi học. Giữ nguyên tất cả các lớp và giờ học. Kiểm tra mọi cặp buổi học, vì một buổi có thể trùng giờ với nhiều buổi khác. Sau khi đổi phòng, cả hai phòng phải hết xung đột. Trả về toàn bộ thời khóa biểu đã sửa dưới dạng một mảng JSON gồm các đối tượng có bốn trường chuỗi: `class`, `room`, `start` và `end`. Dùng định dạng giờ 24 giờ HH:mm. Chỉ trả về mảng JSON, không thêm giải thích hay khối mã Markdown.

| Lớp | Phòng | Bắt đầu | Kết thúc |
| --- | --- | --- | --- |
| L2A | H209 | 08:00 | 12:00 |
| L2B | H209 | 09:00 | 13:00 |
| L3A | H209 | 12:00 | 16:00 |
| L3B | H210 | 13:00 | 17:00 |
