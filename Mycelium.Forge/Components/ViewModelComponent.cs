// ------------------------------------------------------------------------------------------------
// <copyright file="ViewModelComponent.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Components
{
    using Microsoft.AspNetCore.Components;

    /// <summary>
    /// Base component that injects a view model of type <typeparamref name="TViewModel" /> and disposes it
    /// automatically on component unmount when it implements <see cref="IDisposable" />.
    /// </summary>
    /// <typeparam name="TViewModel">The type of the injected view model.</typeparam>
    public abstract class ViewModelComponent<TViewModel> : DisposableComponent where TViewModel : class
    {
        /// <summary>
        /// Gets or sets the injected view model for this component.
        /// </summary>
        [Inject]
        public TViewModel ViewModel { get; set; }

        /// <summary>
        /// Releases unmanaged and - optionally - managed resources, disposing <see cref="ViewModel" />
        /// after component subscriptions when it implements <see cref="IDisposable" />.
        /// </summary>
        /// <param name="disposing">
        /// <c>true</c> to release both managed and unmanaged resources; <c>false</c> to release only
        /// unmanaged resources.
        /// </param>
        protected override void Dispose(bool disposing)
        {
            if (this.IsDisposed)
            {
                return;
            }

            base.Dispose(disposing);

            if (disposing && this.ViewModel is IDisposable disposable)
            {
                disposable.Dispose();
            }
        }
    }
}
