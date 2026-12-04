# QUY TẮC PHÁT TRIỂN & TRA CỨU GEARGO WORKSPACE

## 1. Tra cứu & Định vị Code (Graphify-First - Offline / No API Key)
- Khi bắt đầu phiên làm việc hoặc tra cứu luồng kiến trúc, kiểm tra thư mục `graphify-out/`:
  - Dùng `graphify query "<câu hỏi>" --budget 1500` hoặc đọc `graphify-out/GRAPH_REPORT.md` để định vị module, endpoint, entity và file liên quan.
  - KHÔNG đọc trực tiếp `graphify-out/graph.json` (file quá lớn gây tràn token context).
  - Khi code có thay đổi lớn hoặc thêm module mới, chạy lệnh không tốn API key: `graphify update .` (hoặc `graphify cluster-only . --no-label` để cập nhật cụm mà không cần gọi LLM labeling).
  - Sau khi định vị được file qua graphify, chỉ đọc chính xác phạm vi dòng cần sửa (50-150 dòng quanh hàm), tuyệt đối không đọc toàn bộ file bừa bãi.

## 2. Tiêu chuẩn viết Code (Ponytail Mode - Tối giản & Tối ưu Token)
- Viết ít code mới nhất mà giải quyết trọn vẹn 100% bài toán (The shortest working diff).
- Tận dụng tối đa helper, component, service và pattern đã có trong dự án; cấm tự ý vẽ thêm wrapper, abstraction, class thừa hay tính năng "dự phòng tương lai" khi không được yêu cầu.
- Không in lại toàn bộ file code ra màn hình chat. Chỉ trả về diff ngắn gọn các dòng thay đổi.
- Bắt buộc comment giải thích bằng tiếng Việt cho các đoạn logic phức tạp hoặc nghiệp vụ tài chính/đối soát/thanh toán.
- Kết thúc câu trả lời về code luôn có 1-2 dòng ngắn nêu phần đã bỏ qua/chưa kiểm tra hoặc rủi ro cần lưu ý.
