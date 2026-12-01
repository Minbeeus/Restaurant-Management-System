window.floorplan = {
    tables: [],
    gridSize: 20,
    dotNetRef: null,
    activeTable: null,
    offsetX: 0,
    offsetY: 0,
    _bound: false,
    scale: 1,
    _resizeObserver: null,
    _posResizeObserver: null,

    updateScale: function (containerId, scalerId) {
        const cId = containerId || 'floorplan-container';
        const sId = scalerId || 'floorplan-scaler';
        const container = document.getElementById(cId);
        const scaler = document.getElementById(sId);
        if (!container || !scaler) return;

        // Container visible bounds minus padding
        const padX = 8;
        const padY = 8;
        const availW = Math.max(100, container.clientWidth - padX);
        const availH = Math.max(100, container.clientHeight - padY);

        // Native architectural floorplan canvas dimension is 1240 x 720
        const scale = Math.min(availW / 1240, availH / 720);
        this.scale = scale;
        scaler.style.transform = `scale(${scale})`;
    },

    initPosScaler: function (containerId, scalerId) {
        const cId = containerId || 'pos-floorplan-container';
        const sId = scalerId || 'pos-floorplan-scaler';
        const container = document.getElementById(cId);
        const scaler = document.getElementById(sId);
        if (!container || !scaler) return;

        const doScale = () => {
            const padX = 8;
            const padY = 8;
            const availW = Math.max(100, container.clientWidth - padX);
            const availH = Math.max(100, container.clientHeight - padY);
            const scale = Math.min(availW / 1240, availH / 720);
            scaler.style.transform = `scale(${scale})`;
        };

        doScale();

        if (window.ResizeObserver) {
            if (this._posResizeObserver) {
                this._posResizeObserver.disconnect();
            }
            this._posResizeObserver = new ResizeObserver(() => doScale());
            this._posResizeObserver.observe(container);
        }
        window.addEventListener('resize', doScale);
    },

    init: function (dotNetReference, tablesData) {
        this.dotNetRef = dotNetReference;
        this.tables = tablesData || [];
        
        const canvas = document.getElementById('floorplan-canvas');
        if (!canvas) return;

        // Immediately calculate scale to fit available container bounds
        this.updateScale();

        // Attach ResizeObserver to container for real-time auto-fit
        const container = document.getElementById('floorplan-container');
        if (container && window.ResizeObserver) {
            if (this._resizeObserver) {
                this._resizeObserver.disconnect();
            }
            this._resizeObserver = new ResizeObserver(() => {
                this.updateScale();
            });
            this._resizeObserver.observe(container);
        }

        if (!this._bound) {
            this.onPointerDown = this.onPointerDown.bind(this);
            this.onPointerMove = this.onPointerMove.bind(this);
            this.onPointerUp = this.onPointerUp.bind(this);
            this.onPointerLeave = this.onPointerLeave.bind(this);
            this.onWindowResize = () => this.updateScale();
            window.addEventListener('resize', this.onWindowResize);
            this._bound = true;
        }

        // Cleanup previous listeners if any
        canvas.removeEventListener('pointerdown', this.onPointerDown);
        canvas.removeEventListener('pointermove', this.onPointerMove);
        canvas.removeEventListener('pointerup', this.onPointerUp);
        canvas.removeEventListener('pointerleave', this.onPointerLeave);

        canvas.addEventListener('pointerdown', this.onPointerDown);
        canvas.addEventListener('pointermove', this.onPointerMove);
        canvas.addEventListener('pointerup', this.onPointerUp);
        canvas.addEventListener('pointerleave', this.onPointerLeave);
        
        // Disable native drag and drop to avoid conflicts
        canvas.ondragstart = () => false;
    },

    destroy: function() {
        const canvas = document.getElementById('floorplan-canvas');
        if (canvas) {
            canvas.removeEventListener('pointerdown', this.onPointerDown);
            canvas.removeEventListener('pointermove', this.onPointerMove);
            canvas.removeEventListener('pointerup', this.onPointerUp);
            canvas.removeEventListener('pointerleave', this.onPointerLeave);
        }
        if (this._resizeObserver) {
            this._resizeObserver.disconnect();
            this._resizeObserver = null;
        }
        this.tables = [];
        this.dotNetRef = null;
    },

    updateTables: function(tablesData) {
        this.tables = tablesData || [];
    },

    onPointerDown: function (e) {
        const canvas = document.getElementById('floorplan-canvas');
        if (!canvas || !canvas.classList.contains('edit-mode')) return;

        const target = e.target.closest('.table-element');
        if (!target) return;

        e.preventDefault();

        const tableId = parseInt(target.getAttribute('data-id'));
        this.activeTable = this.tables.find(t => t.tableId === tableId);
        
        if (!this.activeTable) return;

        // Bắt đầu drag
        target.setPointerCapture(e.pointerId);
        target.classList.add('dragging');

        // Bounding rect của canvas và hệ số scale trực tiếp từ kích thước thực tế
        const canvasRect = canvas.getBoundingClientRect();
        const scaleX = canvasRect.width > 0 ? (canvasRect.width / 1240) : (this.scale || 1);
        const scaleY = canvasRect.height > 0 ? (canvasRect.height / 720) : (this.scale || 1);
        
        // Đọc vị trí thực tế hiện tại của element trên canvas để tránh lệch nếu dữ liệu ban đầu chưa đồng bộ
        let currentX = this.activeTable.positionX;
        let currentY = this.activeTable.positionY;
        const styleTransform = target.style.transform;
        if (styleTransform) {
            const match = styleTransform.match(/translate\(([-\d.]+)px,\s*([-\d.]+)px\)/);
            if (match) {
                currentX = parseFloat(match[1]);
                currentY = parseFloat(match[2]);
            }
        }
        this.activeTable.positionX = currentX;
        this.activeTable.positionY = currentY;

        // Tọa độ click tương đối với canvas trong hệ tọa độ chuẩn 1240x720
        const clickX = (e.clientX - canvasRect.left) / scaleX;
        const clickY = (e.clientY - canvasRect.top) / scaleY;

        this.offsetX = clickX - currentX;
        this.offsetY = clickY - currentY;
    },

    onPointerMove: function (e) {
        if (!this.activeTable) return;

        const canvas = document.getElementById('floorplan-canvas');
        if (!canvas) return;
        const canvasRect = canvas.getBoundingClientRect();
        const scaleX = canvasRect.width > 0 ? (canvasRect.width / 1240) : (this.scale || 1);
        const scaleY = canvasRect.height > 0 ? (canvasRect.height / 720) : (this.scale || 1);
        
        // Tọa độ chuột mới tương đối với canvas trong hệ tọa độ chuẩn 1240x720
        let newX = (e.clientX - canvasRect.left) / scaleX - this.offsetX;
        let newY = (e.clientY - canvasRect.top) / scaleY - this.offsetY;

        // Snap to grid
        newX = Math.round(newX / this.gridSize) * this.gridSize;
        newY = Math.round(newY / this.gridSize) * this.gridSize;

        // Boundary Check (trong hệ tọa độ 1240 x 720)
        const tableW = this.activeTable.width || 80;
        const tableH = this.activeTable.height || 80;
        if (newX < 0) newX = 0;
        if (newY < 0) newY = 0;
        if (newX + tableW > 1240) newX = 1240 - tableW;
        if (newY + tableH > 720) newY = 720 - tableH;

        this.activeTable.positionX = newX;
        this.activeTable.positionY = newY;

        // Cập nhật DOM
        const element = document.querySelector(`.table-element[data-id='${this.activeTable.tableId}']`);
        if (element) {
            element.style.transform = `translate(${newX}px, ${newY}px)`;
        }

        // Check va chạm (Collision)
        this.checkCollisions();
    },

    onPointerUp: function (e) {
        if (!this.activeTable) return;
        
        const target = document.querySelector(`.table-element[data-id='${this.activeTable.tableId}']`);
        if (target) {
            target.releasePointerCapture(e.pointerId);
            target.classList.remove('dragging');
        }

        const hasCollision = this.checkCollisions();

        // Gửi kết quả về Blazor
        if (this.dotNetRef) {
            this.dotNetRef.invokeMethodAsync(
                'OnTableMoved', 
                this.activeTable.tableId, 
                this.activeTable.positionX, 
                this.activeTable.positionY,
                hasCollision
            );
        }

        this.activeTable = null;
    },

    onPointerLeave: function(e) {
        if (this.activeTable) {
            this.onPointerUp(e);
        }
    },

    checkCollisions: function() {
        let hasGlobalCollision = false;

        document.querySelectorAll('.table-element').forEach(el => el.classList.remove('collision'));

        for (let i = 0; i < this.tables.length; i++) {
            for (let j = i + 1; j < this.tables.length; j++) {
                const t1 = this.tables[i];
                const t2 = this.tables[j];

                if (this.rectIntersect(t1, t2)) {
                    hasGlobalCollision = true;
                    const el1 = document.querySelector(`.table-element[data-id='${t1.tableId}']`);
                    const el2 = document.querySelector(`.table-element[data-id='${t2.tableId}']`);
                    if (el1) el1.classList.add('collision');
                    if (el2) el2.classList.add('collision');
                }
            }
        }
        
        return hasGlobalCollision;
    },

    rectIntersect: function(r1, r2) {
        let w1 = (r1.rotation % 180 !== 0) ? r1.height : r1.width;
        let h1 = (r1.rotation % 180 !== 0) ? r1.width : r1.height;
        let w2 = (r2.rotation % 180 !== 0) ? r2.height : r2.width;
        let h2 = (r2.rotation % 180 !== 0) ? r2.width : r2.height;

        return !(r2.positionX >= r1.positionX + w1 || 
                 r2.positionX + w2 <= r1.positionX || 
                 r2.positionY >= r1.positionY + h1 || 
                 r2.positionY + h2 <= r1.positionY);
    }
};
