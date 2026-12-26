using Autodesk.AutoCAD.DatabaseServices;
using System;
using System.Collections.Generic;

namespace AutoRoids.GameBuild.Cache
{
    internal sealed class clsCacheTransactionScope : IDisposable
    {
        private static readonly Dictionary<Database, List<clsCacheTransactionScope>> activeByDatabase =
            new Dictionary<Database, List<clsCacheTransactionScope>>();
        private static readonly Dictionary<Transaction, clsCacheTransactionScope> activeTransactions =
            new Dictionary<Transaction, clsCacheTransactionScope>(ReferenceEqualityComparer.Instance);
        private readonly Database database;
        private readonly Transaction transaction;
        private readonly clsCacheTransactionScope parent;
        private readonly List<Action> commitActions = new List<Action>();
        private readonly List<Action> rollbackActions = new List<Action>();
        private bool committed;
        private bool disposed;

        internal clsCacheTransactionScope(Database database, Transaction transaction)
        {
            this.database = database;
            this.transaction = transaction;
            if (activeTransactions.ContainsKey(transaction))
                throw new InvalidOperationException("A cache transaction scope already exists for this transaction.");

            if (!activeByDatabase.TryGetValue(database, out List<clsCacheTransactionScope> scopes))
            {
                scopes = new List<clsCacheTransactionScope>();
                activeByDatabase.Add(database, scopes);
            }
            parent = scopes.Count == 0 ? null : scopes[scopes.Count - 1];
            if (parent != null && parent.committed)
                throw new InvalidOperationException("A completed cache transaction scope cannot have nested scopes.");
            scopes.Add(this);
            activeTransactions.Add(transaction, this);
        }

        internal static void Enlist(Database database, Transaction transaction,
                                    Action onCommit, Action onRollback)
        {
            if (transaction == null || !activeTransactions.TryGetValue(transaction, out clsCacheTransactionScope transactionScope) ||
                transactionScope.database != database || transactionScope.committed || transactionScope.disposed)
                throw new InvalidOperationException("Cache operations require the matching active drawing transaction scope.");

            if (onCommit != null)
                transactionScope.commitActions.Add(onCommit);
            if (onRollback != null)
                transactionScope.rollbackActions.Add(onRollback);
        }

        internal void Commit()
        {
            if (disposed || committed)
                throw new InvalidOperationException("The cache transaction scope is already complete.");
            if (!activeByDatabase.TryGetValue(database, out List<clsCacheTransactionScope> scopes) ||
                scopes.Count == 0 || scopes[scopes.Count - 1] != this)
                throw new InvalidOperationException("Cache transaction scopes must be committed in reverse nesting order.");

            if (parent != null)
            {
                parent.commitActions.AddRange(commitActions);
                parent.rollbackActions.AddRange(rollbackActions);
                committed = true;
                commitActions.Clear();
                rollbackActions.Clear();
                return;
            }

            committed = true;
            try
            {
                foreach (Action action in commitActions)
                    action();
            }
            finally
            {
                commitActions.Clear();
                rollbackActions.Clear();
            }
        }

        public void Dispose()
        {
            if (disposed)
                return;

            if (!activeByDatabase.TryGetValue(database, out List<clsCacheTransactionScope> scopes) ||
                scopes.Count == 0 || scopes[scopes.Count - 1] != this)
                throw new InvalidOperationException("Cache transaction scopes must be disposed in reverse nesting order.");

            disposed = true;
            activeTransactions.Remove(transaction);
            scopes.RemoveAt(scopes.Count - 1);
            if (scopes.Count == 0)
                activeByDatabase.Remove(database);

            if (!committed)
            {
                for (int i = rollbackActions.Count - 1; i >= 0; i--)
                    rollbackActions[i]();
            }
            rollbackActions.Clear();
            commitActions.Clear();
        }
    }

    internal sealed class clsDatabaseCache<T> where T : class
    {
        private readonly Dictionary<Database, T> entries = new Dictionary<Database, T>();

        internal T GetOrCreate(Database database, Func<T> create)
        {
            if (!entries.TryGetValue(database, out T value))
            {
                value = create();
                entries.Add(database, value);
                database.DatabaseToBeDestroyed += OnDatabaseToBeDestroyed;
            }
            return value;
        }

        internal bool TryGetValue(Database database, out T value)
        {
            return entries.TryGetValue(database, out value);
        }

        private void OnDatabaseToBeDestroyed(object sender, EventArgs e)
        {
            if (sender is Database database)
            {
                database.DatabaseToBeDestroyed -= OnDatabaseToBeDestroyed;
                entries.Remove(database);
            }
        }
    }
}