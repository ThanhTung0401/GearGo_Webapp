#!/bin/bash

# Xác định thư mục chứa script để đảm bảo chạy đúng từ bất kỳ thư mục nào
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
cd "$SCRIPT_DIR" || exit 1

# Tên file PDF/jobname đầu ra
JOB_NAME="bao-cao-final"
MAIN_FILE="main.tex"

# Hàm gọi script dọn dẹp file tạm
clean_temp_files() {
    "$SCRIPT_DIR/clean.sh"
}

# Hàm chạy compile đầy đủ
full_compile() {
    echo "🚀 Bắt đầu biên dịch ĐẦY ĐỦ (3 lần)..."

    echo "📝 Lần 1: Khởi tạo cấu trúc..."
    xelatex -jobname=$JOB_NAME -halt-on-error -shell-escape $MAIN_FILE > /dev/null
    if [ $? -ne 0 ]; then
        echo "❌ Lỗi ở lần biên dịch thứ 1. Đang chạy lại trực tiếp để hiển thị lỗi:"
        xelatex -jobname=$JOB_NAME -halt-on-error -shell-escape $MAIN_FILE
        exit 1
    fi

    echo "📚 Lần 2: Cập nhật tài liệu tham khảo (BibTeX)..."
    bibtex $JOB_NAME > /dev/null

    echo "🔄 Lần 3: Cập nhật Mục lục & liên kết..."
    xelatex -jobname=$JOB_NAME -halt-on-error -shell-escape $MAIN_FILE > /dev/null

    echo "✨ Lần 4: Hoàn thiện..."
    xelatex -jobname=$JOB_NAME -halt-on-error -shell-escape $MAIN_FILE

    if [ $? -eq 0 ]; then
        echo "✅ Biên dịch đầy đủ hoàn tất!"
    else
        echo "❌ Có lỗi xảy ra trong quá trình hoàn thiện."
        exit 1
    fi
}

# Hàm chạy compile nhanh
fast_compile() {
    echo "⚡ Chạy biên dịch NHANH (1 lần)..."
    xelatex -jobname=$JOB_NAME -halt-on-error -shell-escape $MAIN_FILE
    if [ $? -eq 0 ]; then
        echo "✅ Biên dịch nhanh hoàn tất!"
    else
        echo "❌ Biên dịch thất bại."
        exit 1
    fi
}

# Xử lý tham số dòng lệnh
case "$1" in
    --clean|-c)
        clean_temp_files
        exit 0
        ;;
    --full|-f)
        clean_temp_files
        full_compile
        ;;
    --fast)
        fast_compile
        ;;
    --help|-h)
        echo "Cách sử dụng compile.sh:"
        echo "  ./compile.sh             : Biên dịch ĐẦY ĐỦ và tự động dọn dẹp sau khi xong"
        echo "  ./compile.sh --full (-f)  : Biên dịch ĐẦY ĐỦ (clean cache, chạy xelatex + bibtex, tự động dọn dẹp)"
        echo "  ./compile.sh --fast       : Biên dịch NHANH (chạy xelatex 1 lần, tự động dọn dẹp)"
        echo "  ./compile.sh --clean (-c) : Chỉ dọn dẹp các file phụ trợ (.aux, .toc, .log...)"
        echo "  ./compile.sh --help (-h)  : Hiển thị hướng dẫn này"
        exit 0
        ;;
    *)
        # Mặc định: Chạy biên dịch đầy đủ để cập nhật mục lục và tài liệu tham khảo
        clean_temp_files
        full_compile
        ;;
esac

# Tự động dọn dẹp toàn bộ file phụ trợ và rác sau khi biên dịch
"$SCRIPT_DIR/clean.sh"
