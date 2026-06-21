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

        $.ajax({
            url: self.options.viewUrl,
            type: 'GET',
            data: args,
            success: function (html) {
                $modalContent.html(html);

                if (self.options.scriptUrl) {
                    var cacheBuster = "?v=" + new Date().getTime();

                    $('script[src^="' + self.options.scriptUrl + '"]').remove();

                    var script = document.createElement('script');
                    script.type = 'text/javascript';
                    script.src = self.options.scriptUrl + cacheBuster;

                    document.body.appendChild(script);
                }

                $modal.modal('show');
                self._bindFormSubmit($modal, $modalContent);
            },
            error: function () {
                alert('Failed to load modal contents. Please try again.');
            }
        });
    };

    ModalManager.prototype._bindFormSubmit = function ($modal, $modalContent) {
        var self = this;
        var $form = $modalContent.find('form');

        if ($form.length > 0) {
            $form.on('submit', function (e) {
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
                            $modal.modal('hide');
                            self._onResultCallbacks.forEach(function (callback) {
                                callback(response);
                            });
                        } else {
                            $modalContent.html(response);
                            self._bindFormSubmit($modal, $modalContent);
                        }
                    },
                    error: function () {
                        alert('An error occurred while saving the data.');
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