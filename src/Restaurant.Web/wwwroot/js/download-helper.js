window.downloadFileFromBytes = (fileName, contentType, byteArray) => {
    try {
        const blob = new Blob([new Uint8Array(byteArray)], { type: contentType });
        const url = URL.createObjectURL(blob);
        const a = document.createElement('a');
        a.style.display = 'none';
        a.href = url;
        a.download = fileName;
        document.body.appendChild(a);
        a.click();
        setTimeout(() => {
            if (document.body.contains(a)) {
                document.body.removeChild(a);
            }
            URL.revokeObjectURL(url);
        }, 1500);
    } catch (err) {
        console.error("Error downloading file from bytes:", err);
    }
};

window.copyToClipboard = async (text) => {
    if (!text) return false;
    try {
        if (navigator.clipboard && window.isSecureContext) {
            await navigator.clipboard.writeText(text);
            return true;
        }
    } catch (e) {
        console.warn("navigator.clipboard failed, attempting fallback:", e);
    }
    try {
        const textArea = document.createElement("textarea");
        textArea.value = text;
        textArea.style.position = "fixed";
        textArea.style.left = "-999999px";
        textArea.style.top = "-999999px";
        document.body.appendChild(textArea);
        textArea.focus();
        textArea.select();
        const success = document.execCommand('copy');
        document.body.removeChild(textArea);
        return success;
    } catch (err) {
        console.error("Fallback clipboard copy failed:", err);
        return false;
    }
};

window.downloadDecoratedQrStandee = async (fileName, tableName, areaName, byteArray) => {
    try {
        // 1. Convert QR byte array to Image object
        const blob = new Blob([new Uint8Array(byteArray)], { type: 'image/png' });
        const qrUrl = URL.createObjectURL(blob);
        
        const qrImage = new Image();
        await new Promise((resolve, reject) => {
            qrImage.onload = resolve;
            qrImage.onerror = reject;
            qrImage.src = qrUrl;
        });

        // 2. Setup High-Resolution Canvas (800 x 1180 px - standard table standee / card ratio)
        const canvas = document.createElement('canvas');
        canvas.width = 800;
        canvas.height = 1180;
        const ctx = canvas.getContext('2d');

        // Helper: Rounded Rectangle
        function roundRect(ctx, x, y, width, height, radius) {
            ctx.beginPath();
            ctx.moveTo(x + radius, y);
            ctx.lineTo(x + width - radius, y);
            ctx.quadraticCurveTo(x + width, y, x + width, y + radius);
            ctx.lineTo(x + width, y + height - radius);
            ctx.quadraticCurveTo(x + width, y + height, x + width - radius, y + height);
            ctx.lineTo(x + radius, y + height);
            ctx.quadraticCurveTo(x, y + height, x, y + height - radius);
            ctx.lineTo(x, y + radius);
            ctx.quadraticCurveTo(x, y, x + radius, y);
            ctx.closePath();
        }

        // --- BACKGROUND ---
        // Mozzarella Cream gradient background
        const bgGrad = ctx.createLinearGradient(0, 0, 0, canvas.height);
        bgGrad.addColorStop(0, '#FCFBF7');
        bgGrad.addColorStop(0.5, '#FBF9F2');
        bgGrad.addColorStop(1, '#F3EFE6');
        ctx.fillStyle = bgGrad;
        ctx.fillRect(0, 0, canvas.width, canvas.height);

        // --- BORDERS (Double Luxury Border) ---
        // Outer Border (Basil Green #486500, 8px)
        ctx.strokeStyle = '#486500';
        ctx.lineWidth = 7;
        roundRect(ctx, 24, 24, canvas.width - 48, canvas.height - 48, 32);
        ctx.stroke();

        // Inner Border (Gold #C5A059, 2px)
        ctx.strokeStyle = '#C5A059';
        ctx.lineWidth = 2;
        roundRect(ctx, 36, 36, canvas.width - 72, canvas.height - 72, 24);
        ctx.stroke();

        // Corner Flourishes (4 corners gold accents)
        const cornerSize = 16;
        const corners = [
            [44, 44],
            [canvas.width - 44, 44],
            [44, canvas.height - 44],
            [canvas.width - 44, canvas.height - 44]
        ];
        ctx.fillStyle = '#C5A059';
        corners.forEach(([cx, cy]) => {
            ctx.beginPath();
            ctx.arc(cx, cy, 4, 0, Math.PI * 2);
            ctx.fill();
        });

        // --- HEADER: BRAND IDENTITY ---
        // Culinary Icon (Decorative Basil Leaf & Star)
        ctx.fillStyle = '#486500';
        ctx.font = '22px sans-serif';
        ctx.textAlign = 'center';
        ctx.fillText('🌿  ✦  🍕', 400, 85);

        // Restaurant Name
        ctx.fillStyle = '#2F4300';
        ctx.font = 'bold 38px "Montserrat", "Playfair Display", "Segoe UI", sans-serif';
        ctx.letterSpacing = '3px';
        ctx.fillText('PIZZA CONNER', 400, 130);
        ctx.letterSpacing = '0px';

        // Slogan / Subtitle
        ctx.fillStyle = '#8C7853';
        ctx.font = 'bold 13px "Montserrat", sans-serif';
        ctx.letterSpacing = '4px';
        ctx.fillText('AUTHENTIC ITALIAN CULINARY & PIZZA', 400, 158);
        ctx.letterSpacing = '0px';

        // Decorative Ribbon Line
        ctx.strokeStyle = '#C5A059';
        ctx.lineWidth = 1.5;
        ctx.beginPath();
        ctx.moveTo(180, 180);
        ctx.lineTo(360, 180);
        ctx.moveTo(440, 180);
        ctx.lineTo(620, 180);
        ctx.stroke();

        ctx.fillStyle = '#C5A059';
        ctx.beginPath();
        ctx.arc(400, 180, 5, 0, Math.PI * 2);
        ctx.fill();

        // --- TABLE NAME BADGE ---
        const badgeWidth = 360;
        const badgeHeight = 72;
        const badgeX = (canvas.width - badgeWidth) / 2;
        const badgeY = 205;

        // Badge Shadow
        ctx.shadowColor = 'rgba(72, 101, 0, 0.25)';
        ctx.shadowBlur = 16;
        ctx.shadowOffsetY = 6;

        // Badge Gradient
        const badgeGrad = ctx.createLinearGradient(badgeX, badgeY, badgeX, badgeY + badgeHeight);
        badgeGrad.addColorStop(0, '#486500');
        badgeGrad.addColorStop(1, '#374E00');
        ctx.fillStyle = badgeGrad;
        roundRect(ctx, badgeX, badgeY, badgeWidth, badgeHeight, 20);
        ctx.fill();

        // Reset Shadow
        ctx.shadowColor = 'transparent';
        ctx.shadowBlur = 0;
        ctx.shadowOffsetY = 0;

        // Table Name Text inside badge
        ctx.fillStyle = '#FFFFFF';
        ctx.font = 'bold 34px "Montserrat", sans-serif';
        ctx.letterSpacing = '2px';
        ctx.fillText((tableName || 'BÀN ĂN').toUpperCase(), 400, badgeY + 48);
        ctx.letterSpacing = '0px';

        // Area Name Subtext
        if (areaName && areaName.trim().length > 0) {
            ctx.fillStyle = '#486500';
            ctx.font = 'bold 15px "Segoe UI", sans-serif';
            ctx.fillText(`• ${areaName.trim()} •`, 400, badgeY + badgeHeight + 28);
        }

        // --- QR CODE DISPLAY BOX ---
        const qrBoxSize = 510;
        const qrBoxX = (canvas.width - qrBoxSize) / 2;
        const qrBoxY = areaName && areaName.trim().length > 0 ? 335 : 320;

        // QR Box Shadow
        ctx.shadowColor = 'rgba(0, 0, 0, 0.08)';
        ctx.shadowBlur = 25;
        ctx.shadowOffsetY = 8;

        // QR Box Background (Pure White)
        ctx.fillStyle = '#FFFFFF';
        roundRect(ctx, qrBoxX, qrBoxY, qrBoxSize, qrBoxSize, 28);
        ctx.fill();

        // QR Box Border
        ctx.strokeStyle = '#E5E7EB';
        ctx.lineWidth = 2;
        roundRect(ctx, qrBoxX, qrBoxY, qrBoxSize, qrBoxSize, 28);
        ctx.stroke();

        // Reset Shadow
        ctx.shadowColor = 'transparent';
        ctx.shadowBlur = 0;
        ctx.shadowOffsetY = 0;

        // Decorative corner L-brackets on QR box
        ctx.strokeStyle = '#486500';
        ctx.lineWidth = 3.5;
        const bracketLen = 22;
        const pad = 16;
        // Top-Left
        ctx.beginPath();
        ctx.moveTo(qrBoxX + pad, qrBoxY + pad + bracketLen);
        ctx.lineTo(qrBoxX + pad, qrBoxY + pad);
        ctx.lineTo(qrBoxX + pad + bracketLen, qrBoxY + pad);
        // Top-Right
        ctx.moveTo(qrBoxX + qrBoxSize - pad - bracketLen, qrBoxY + pad);
        ctx.lineTo(qrBoxX + qrBoxSize - pad, qrBoxY + pad);
        ctx.lineTo(qrBoxX + qrBoxSize - pad, qrBoxY + pad + bracketLen);
        // Bottom-Left
        ctx.moveTo(qrBoxX + pad, qrBoxY + qrBoxSize - pad - bracketLen);
        ctx.lineTo(qrBoxX + pad, qrBoxY + qrBoxSize - pad);
        ctx.lineTo(qrBoxX + pad + bracketLen, qrBoxY + qrBoxSize - pad);
        // Bottom-Right
        ctx.moveTo(qrBoxX + qrBoxSize - pad - bracketLen, qrBoxY + qrBoxSize - pad);
        ctx.lineTo(qrBoxX + qrBoxSize - pad, qrBoxY + qrBoxSize - pad);
        ctx.lineTo(qrBoxX + qrBoxSize - pad, qrBoxY + qrBoxSize - pad - bracketLen);
        ctx.stroke();

        // Draw the QR Code image inside
        const qrDrawSize = 440;
        const qrDrawX = qrBoxX + (qrBoxSize - qrDrawSize) / 2;
        const qrDrawY = qrBoxY + (qrBoxSize - qrDrawSize) / 2;
        ctx.drawImage(qrImage, qrDrawX, qrDrawY, qrDrawSize, qrDrawSize);

        // --- SCAN INSTRUCTIONS ---
        const instrY = qrBoxY + qrBoxSize + 48;

        // Camera Icon & Heading
        ctx.fillStyle = '#1F2937';
        ctx.font = 'bold 22px "Montserrat", sans-serif';
        ctx.letterSpacing = '1px';
        ctx.fillText('QUÉT MÃ ĐỂ XEM THỰC ĐƠN & GỌI MÓN', 400, instrY);
        ctx.letterSpacing = '0px';

        // Subtitle instructions
        ctx.fillStyle = '#4B5563';
        ctx.font = 'italic 16px "Segoe UI", sans-serif';
        ctx.fillText('Mở Camera điện thoại hoặc Zalo để quét mã gọi món tại bàn', 400, instrY + 30);

        // English subtext
        ctx.fillStyle = '#9CA3AF';
        ctx.font = '13px "Montserrat", sans-serif';
        ctx.fillText('Scan with phone camera to view menu & order', 400, instrY + 54);

        // --- FOOTER: CONVENIENCE & WISHES ---
        // Divider line
        ctx.strokeStyle = '#D1D5DB';
        ctx.lineWidth = 1;
        ctx.setLineDash([6, 6]);
        ctx.beginPath();
        ctx.moveTo(100, 1070);
        ctx.lineTo(700, 1070);
        ctx.stroke();
        ctx.setLineDash([]);

        // Wi-Fi Details
        ctx.fillStyle = '#486500';
        ctx.font = 'bold 15px "Segoe UI", sans-serif';
        ctx.fillText('📶 Wi-Fi: Pizza Conner   •   Mật khẩu: 88888888', 400, 1105);

        // Italian Greeting
        ctx.fillStyle = '#8C7853';
        ctx.font = 'bold italic 14px "Playfair Display", serif';
        ctx.fillText('✨ Buon Appetito! Chúc Quý Khách Ngon Miệng! ✨', 400, 1135);

        // 3. Convert Canvas to Blob & Trigger Download
        canvas.toBlob((blobResult) => {
            if (!blobResult) {
                console.error("Canvas toBlob failed");
                window.downloadFileFromBytes(fileName, 'image/png', byteArray);
                return;
            }
            const downloadUrl = URL.createObjectURL(blobResult);
            const a = document.createElement('a');
            a.style.display = 'none';
            a.href = downloadUrl;
            a.download = fileName;
            document.body.appendChild(a);
            a.click();
            setTimeout(() => {
                if (document.body.contains(a)) {
                    document.body.removeChild(a);
                }
                URL.revokeObjectURL(downloadUrl);
                URL.revokeObjectURL(qrUrl);
            }, 1500);
        }, 'image/png');

    } catch (err) {
        console.error("Error generating decorated QR standee:", err);
        // Fallback to simple download if canvas fails
        window.downloadFileFromBytes(fileName, 'image/png', byteArray);
    }
};
