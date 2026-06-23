var ModalManager = (function () {
    function ModalManager(options) {
        this.options = options;
        this._modalId = 'DynamicModal_' + this.options.modalClass;
        this._onResultCallbacks = [];
        this._init();
    }

    ModalManager.prototype._init = function () {
        if ($('#' + this._modalId).length === 0) {
            var modalHtml =
                '<div class="modal fade" id="' + this._modalId + '" tabindex="-1" role="dialog" aria-hidden="true">' +
                '  <div class="modal-dialog modal-lg" role="document">' +
                '    <div class="modal-content"></div>' +
                '  </div>' +
                '</div>';
            $('body').append(modalHtml);
        }
    };

    ModalManager.prototype.open = function (args) {
        var self = this;
        var $modal = $('#' + this._modalId);
        var $modalContent = $modal.find('.modal-content');

        // Unbind any stale hide listeners to avoid multi-execution loop configurations
        $modal.off('hidden.bs.modal');

        $.ajax({
            url: self.options.viewUrl,
            type: 'GET',
            data: args,
            success: function (html) {
                self._processAndRenderHtml($modal, $modalContent, html);
                $modal.modal('show');
            },
            error: function () {
                alert('Error loading modal content. Please try again.');
            }
        });
    };

    ModalManager.prototype._processAndRenderHtml = function ($modal, $modalContent, html) {
        var self = this;
        $modalContent.html(html);

        var externalSrcs = [];
        var inlineScripts = [];

        // Parse and isolate script nodes safely
        $modalContent.find('script').each(function () {
            var src = $(this).attr('src');
            if (src) {
                externalSrcs.push(src.split('?')[0]);
            } else {
                inlineScripts.push($(this).text());
            }
            $(this).remove();
        });

        function runInlineScripts() {
            inlineScripts.forEach(function (code) {
                try {
                    eval(code);
                } catch (e) {
                    console.error('Modal runtime inline script error:', e);
                }
            });
            self._bindFormSubmit($modal, $modalContent);
        }

        if (externalSrcs.length === 0) {
            runInlineScripts();
            return;
        }

        var loaded = 0;
        externalSrcs.forEach(function (src) {
            // Check if it's already loaded to avoid tearing it out of context
            if ($('script[src^="' + src + '"]').length > 0) {
                loaded++;
                if (loaded === externalSrcs.length) runInlineScripts();
            } else {
                var script = document.createElement('script');
                script.src = src + '?v=' + Date.now();
                script.onload = script.onerror = function () {
                    loaded++;
                    if (loaded === externalSrcs.length) runInlineScripts();
                };
                document.body.appendChild(script);
            }
        });
    };

    ModalManager.prototype._bindFormSubmit = function ($modal, $modalContent) {
        var self = this;
        var $form = $modalContent.find('form');
        if ($form.length > 0) {
            $form.off('submit').on('submit', function (e) {
                e.preventDefault();
                var formData = new FormData(this);

                $.ajax({
                    url: $form.attr('action') || self.options.viewUrl,
                    type: 'POST',
                    data: formData,
                    contentType: false,
                    processData: false,
                    success: function (response) {
                        if (response && response.success) {
                            // Enforce strict completion execution pipelines
                            $modal.off('hidden.bs.modal');
                            $modal.modal('hide');

                            self._onResultCallbacks.forEach(function (callback) {
                                callback(response);
                            });
                        } else {
                            // Re-parse and execute initialization components on validation postback failure states
                            self._processAndRenderHtml($modal, $modalContent, response);
                        }
                    },
                    error: function () {
                        alert('An error occurred while saving.');
                    }
                });
            });
        }
    };

    ModalManager.prototype.onResult = function (callback) {
        this._onResultCallbacks.push(callback);
    };

    return ModalManager;
})();