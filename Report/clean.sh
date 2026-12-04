#!/bin/bash
# ==============================================================================
# clean.sh - Dọn dẹp tất cả các tệp phụ trợ, tệp rác sinh ra từ LaTeX và hệ thống
# ==============================================================================

# Xác định đường dẫn thư mục
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
ROOT_DIR="$(cd "$SCRIPT_DIR/.." && pwd)"

echo "🧹 Bắt đầu dọn dẹp các tệp tạm và file rác..."

# 1. Dọn dẹp các tệp phụ trợ của LaTeX trong thư mục report và các thư mục con
AUX_EXTS=(
    "aux" "log" "toc" "out" "bbl" "blg" "lof" "lot"
    "run.xml" "bcf" "synctex.gz" "fdb_latexmk" "fls"
    "idx" "ind" "ilg" "nav" "snm" "vrb" "maf"
)

for ext in "${AUX_EXTS[@]}"; do
    find "$SCRIPT_DIR" -type f -name "*.$ext" -delete 2>/dev/null
done

# Xóa thư mục cache của minted nếu có
rm -rf "$SCRIPT_DIR"/_minted* "$SCRIPT_DIR"/**/_minted* 2>/dev/null

# 2. Dọn dẹp các tệp rác thử nghiệm font ở thư mục gốc
rm -f "$ROOT_DIR"/test_*.aux "$ROOT_DIR"/test_*.log "$ROOT_DIR"/test_*.pdf "$ROOT_DIR"/test_*.tex 2>/dev/null

# 3. Dọn dẹp các tệp phụ trợ trong thư mục assignments/ và tmp/ (nếu có)
if [ -d "$ROOT_DIR/assignments" ]; then
    for ext in "${AUX_EXTS[@]}"; do
        find "$ROOT_DIR/assignments" -type f -name "*.$ext" -delete 2>/dev/null
    done
fi

if [ -d "$ROOT_DIR/tmp" ]; then
    rm -f "$ROOT_DIR"/tmp/*.aux "$ROOT_DIR"/tmp/*.log "$ROOT_DIR"/tmp/*.out 2>/dev/null
fi

# 4. Dọn dẹp các tệp tạm thời hệ thống (nếu có)
find "$ROOT_DIR" -type f \( -name "*.tmp" -o -name "*.bak" -o -name "*~" -o -name ".DS_Store" \) -delete 2>/dev/null

echo "✨ Dọn dẹp hoàn tất! Đã làm sạch toàn bộ tệp phụ trợ, giữ lại mã nguồn và bản xuất PDF."
