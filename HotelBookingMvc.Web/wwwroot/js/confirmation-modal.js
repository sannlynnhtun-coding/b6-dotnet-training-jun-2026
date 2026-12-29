/**
 * KS7 Hotel Booking Management System
 * Premium Glassmorphism Confirmation Modal Controller
 * Vanilla JavaScript (Zero External Dependencies)
 */

(function () {
    'use strict';

    // DOM Elements
    let overlay = null;
    let card = null;
    let titleEl = null;
    let descEl = null;
    let cancelBtn = null;
    let okBtn = null;
    let okTextSpan = null;
    let closeBtn = null;

    // State Tracking
    let activePendingAction = null;
    let previousActiveElement = null;
    let isSubmitting = false;

    // Defaults
    const DEFAULTS = {
        title: 'Are you sure?',
        message: 'Do you want to continue with this action?',
        confirmText: 'Yes, Confirm',
        cancelText: 'No, Cancel',
        variant: 'default' // 'default' (blue gradient) or 'danger' (red gradient)
    };

    /**
     * Cache modal DOM references
     */
    function initModalElements() {
        overlay = document.getElementById('ksConfirmationModalOverlay');
        if (!overlay) return false;

        card = document.getElementById('ksConfirmationCard');
        titleEl = document.getElementById('ksConfirmTitle');
        descEl = document.getElementById('ksConfirmDesc');
        cancelBtn = document.getElementById('ksConfirmCancelBtn');
        okBtn = document.getElementById('ksConfirmOkBtn');
        okTextSpan = document.getElementById('ksConfirmOkText');
        closeBtn = document.getElementById('ksConfirmCloseBtn');

        // Bind core modal event listeners once
        cancelBtn?.addEventListener('click', handleCancel);
        closeBtn?.addEventListener('click', handleCancel);
        okBtn?.addEventListener('click', handleConfirm);

        // Click outside on overlay backdrop to close
        overlay.addEventListener('click', function (e) {
            if (e.target === overlay && !isSubmitting) {
                handleCancel();
            }
        });

        // Keyboard events: Escape to close and Tab trapping
        document.addEventListener('keydown', handleKeydown);

        return true;
    }

    /**
     * Traps keyboard focus inside the modal dialog
     */
    function handleKeydown(e) {
        if (!isOpen()) return;

        if (e.key === 'Escape' || e.key === 'Esc') {
            if (!isSubmitting) {
                e.preventDefault();
                handleCancel();
            }
            return;
        }

        if (e.key === 'Tab') {
            const focusableElements = card.querySelectorAll(
                'button:not([disabled]), [href], input:not([disabled]), select:not([disabled]), textarea:not([disabled]), [tabindex]:not([tabindex="-1"])'
            );
            if (!focusableElements.length) return;

            const firstEl = focusableElements[0];
            const lastEl = focusableElements[focusableElements.length - 1];

            if (e.shiftKey) {
                if (document.activeElement === firstEl) {
                    e.preventDefault();
                    lastEl.focus();
                }
            } else {
                if (document.activeElement === lastEl) {
                    e.preventDefault();
                    firstEl.focus();
                }
            }
        }
    }

    function isOpen() {
        return overlay && overlay.classList.contains('is-active');
    }

    /**
     * Show modal dialog with custom options
     * @param {Object} options 
     * @returns {Promise<boolean>} Resolves true on confirm, false on cancel
     */
    function show(options = {}) {
        return new Promise((resolve) => {
            if (!overlay && !initModalElements()) {
                // If modal markup is not present in the DOM, fallback gracefully
                const confirmed = window.confirm(options.message || DEFAULTS.message);
                resolve(confirmed);
                return;
            }

            // Save currently focused element to return to after close
            previousActiveElement = document.activeElement;

            const title = options.title || DEFAULTS.title;
            const message = options.message || DEFAULTS.message;
            const confirmText = options.confirmText || DEFAULTS.confirmText;
            const cancelText = options.cancelText || DEFAULTS.cancelText;
            const variant = options.variant || DEFAULTS.variant;

            // Update modal text and variant
            if (titleEl) titleEl.textContent = title;
            if (descEl) descEl.textContent = message;
            if (okTextSpan) okTextSpan.textContent = confirmText;
            if (cancelBtn) cancelBtn.textContent = cancelText;

            if (card) {
                card.setAttribute('data-variant', variant);
            }

            // Reset submission state
            isSubmitting = false;
            if (okBtn) {
                okBtn.disabled = false;
                okBtn.classList.remove('is-loading');
            }
            if (cancelBtn) {
                cancelBtn.disabled = false;
            }

            // Save callback
            activePendingAction = {
                resolve: resolve,
                targetForm: options.targetForm || null,
                targetLink: options.targetLink || null,
                customCallback: options.onConfirm || null
            };

            // Display modal
            overlay.classList.add('is-active');
            overlay.setAttribute('aria-hidden', 'false');

            // Prevent background page scrolling
            document.body.style.overflow = 'hidden';

            // Auto-focus safe action (Cancel button)
            window.requestAnimationFrame(() => {
                cancelBtn?.focus();
            });
        });
    }

    /**
     * Close modal dialog
     */
    function hide() {
        if (!overlay) return;

        overlay.classList.remove('is-active');
        overlay.setAttribute('aria-hidden', 'true');
        document.body.style.overflow = '';

        // Restore focus
        if (previousActiveElement && typeof previousActiveElement.focus === 'function') {
            previousActiveElement.focus();
        }

        activePendingAction = null;
        isSubmitting = false;
    }

    /**
     * User confirmed the action
     */
    function handleConfirm() {
        if (isSubmitting || !activePendingAction) return;
        isSubmitting = true;

        // Loading state to prevent repeated clicks & double form submission
        if (okBtn) {
            okBtn.disabled = true;
            okBtn.classList.add('is-loading');
            if (okTextSpan) okTextSpan.textContent = 'Processing...';
        }
        if (cancelBtn) {
            cancelBtn.disabled = true;
        }

        const action = activePendingAction;

        // 1. If a custom callback was supplied
        if (typeof action.customCallback === 'function') {
            action.customCallback();
        }

        // 2. Resolve Promise
        if (action.resolve) {
            action.resolve(true);
        }

        // 3. Execute original target form submission (e.g. Delete, Cancel Booking POST)
        if (action.targetForm) {
            // Use HTMLFormElement.prototype.submit to bypass any submit event listeners
            // and guarantee native form submission with anti-forgery token preserved
            window.setTimeout(() => {
                try {
                    HTMLFormElement.prototype.submit.call(action.targetForm);
                } catch (err) {
                    action.targetForm.submit();
                }
            }, 100);
            return;
        }

        // 4. Navigate link if target was an anchor
        if (action.targetLink) {
            window.location.href = action.targetLink;
            return;
        }

        // Otherwise close modal if not navigating away
        hide();
    }

    /**
     * User cancelled the action
     */
    function handleCancel() {
        if (isSubmitting) return;

        if (activePendingAction && activePendingAction.resolve) {
            activePendingAction.resolve(false);
        }

        hide();
    }

    /**
     * Global Event Delegation: Automatically intercepts clicks and form submissions
     * on any element with data-confirm attributes!
     */
    function setupDelegatedListeners() {
        // Intercept form submission
        document.addEventListener('submit', function (e) {
            const form = e.target;
            if (!form || !form.hasAttribute('data-confirm')) return;

            // Check if form has already been confirmed
            if (form.getAttribute('data-ks-confirmed') === 'true') {
                form.removeAttribute('data-ks-confirmed');
                return;
            }

            e.preventDefault();

            const message = form.getAttribute('data-confirm') || form.getAttribute('data-confirm-message');
            const title = form.getAttribute('data-confirm-title') || DEFAULTS.title;
            const confirmText = form.getAttribute('data-confirm-btn') || DEFAULTS.confirmText;
            const cancelText = form.getAttribute('data-cancel-btn') || DEFAULTS.cancelText;
            const variant = form.getAttribute('data-confirm-variant') || 'default';

            show({
                title: title,
                message: message,
                confirmText: confirmText,
                cancelText: cancelText,
                variant: variant,
                targetForm: form
            });
        }, true);

        // Intercept button or link clicks with data-confirm
        document.addEventListener('click', function (e) {
            const target = e.target.closest('[data-confirm]');
            if (!target) return;

            // If the element is a form, the 'submit' handler above handles it
            if (target.tagName.toLowerCase() === 'form') return;

            // Check if this button belongs to a form
            const form = target.closest('form');

            // If it's a submit button inside a form, let form submission or this click trigger confirmation
            if (target.tagName.toLowerCase() === 'button' && target.type === 'submit' && form) {
                // If form already has data-confirm, form handler will catch it
                if (form.hasAttribute('data-confirm')) return;

                e.preventDefault();

                const message = target.getAttribute('data-confirm') || target.getAttribute('data-confirm-message');
                const title = target.getAttribute('data-confirm-title') || DEFAULTS.title;
                const confirmText = target.getAttribute('data-confirm-btn') || DEFAULTS.confirmText;
                const cancelText = target.getAttribute('data-cancel-btn') || DEFAULTS.cancelText;
                const variant = target.getAttribute('data-confirm-variant') || 'default';

                show({
                    title: title,
                    message: message,
                    confirmText: confirmText,
                    cancelText: cancelText,
                    variant: variant,
                    targetForm: form
                });
                return;
            }

            // If it's an anchor link
            if (target.tagName.toLowerCase() === 'a' && target.href) {
                e.preventDefault();

                const message = target.getAttribute('data-confirm') || target.getAttribute('data-confirm-message');
                const title = target.getAttribute('data-confirm-title') || DEFAULTS.title;
                const confirmText = target.getAttribute('data-confirm-btn') || DEFAULTS.confirmText;
                const cancelText = target.getAttribute('data-cancel-btn') || DEFAULTS.cancelText;
                const variant = target.getAttribute('data-confirm-variant') || 'default';

                show({
                    title: title,
                    message: message,
                    confirmText: confirmText,
                    cancelText: cancelText,
                    variant: variant,
                    targetLink: target.href
                });
            }
        });
    }

    // Initialize on DOM ready
    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', function () {
            initModalElements();
            setupDelegatedListeners();
        });
    } else {
        initModalElements();
        setupDelegatedListeners();
    }

    // Expose programmatic API to global window object
    window.KSConfirm = {
        show: show,
        hide: hide,
        isOpen: isOpen
    };

})();
